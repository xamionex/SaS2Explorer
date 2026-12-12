using System.Collections;
using SaS2Explorer.CacheObject;
using SaS2Explorer.CacheObject.Views;
using SaS2Explorer.UI;
using SaS2Explorer.UI.Panels;
using SaS2Explorer.Utility;
using Color = Common.Color;

namespace SaS2Explorer.Inspectors
{
    [Flags]
    public enum MemberFilter
    {
        None = 0,
        Property = 1,
        Field = 2,
        Constructor = 4,
        Method = 8,
        All = Property | Field | Method | Constructor,
    }

    public class ReflectionInspector : InspectorBase, ICellPoolDataSource<CacheMemberCell>, ICacheObjectController
    {
        public CacheObjectBase ParentCacheObject { get; set; }
        public bool StaticOnly { get; internal set; }
        public bool CanWrite => true;

        public bool AutoUpdateWanted => autoUpdateToggle != null && autoUpdateToggle.isOn;

        List<CacheMember> members = new();
        readonly List<CacheMember> filteredMembers = new();

        string nameFilter;
        BindingFlags scopeFlagsFilter;
        MemberFilter memberFilter = MemberFilter.All;

        // Updating

        bool refreshWanted;
        string lastNameFilter;
        BindingFlags lastFlagsFilter;
        MemberFilter lastMemberFilter = MemberFilter.All;
        float timeOfLastAutoUpdate;

        // UI

        static readonly Color disabledButtonColor = new(0.24f, 0.24f, 0.24f);
        static readonly Color enabledButtonColor = new(0.2f, 0.27f, 0.2f);

        public UIObject ContentRoot { get; private set; }
        public ScrollPool<CacheMemberCell> MemberScrollPool { get; private set; }
        public int ItemCount => filteredMembers.Count;
        public string TabButtonText { get; set; }
        public float GetItemHeight(int index)
        {
            // A row with an expanded value editor grows exactly as tall as the
            // editor UI, plus a 30px gap so the editor never touches the next
            // row's name. Height comes from the cached value (set when the
            // editor is built), never from live UI that may be recycled.
            if (index >= 0 && index < filteredMembers.Count)
            {
                var member = filteredMembers[index];
                if (member.SubContentShowWanted)
                    return 32f + member.EditorContentHeight + 30f;
            }
            return 0f;
        }



        Text nameText;
        Text assemblyText;
        Toggle autoUpdateToggle;

        ButtonRef copyButton;
        ButtonRef makeGenericButton;

        InputFieldRef filterInputField;
        readonly List<Toggle> memberTypeToggles = new();
        readonly Dictionary<BindingFlags, ButtonRef> scopeFilterButtons = new();

        // Setup

        public override void OnBorrowedFromPool(object target)
        {
            base.OnBorrowedFromPool(target);

            SetTarget(target);
        }

        public override void CloseInspector()
        {
            InspectorManager.ReleaseInspector(this);
        }

        public override void OnReturnToPool()
        {
            foreach (CacheMember member in members)
            {
                member.UnlinkFromView();
                member.ReleasePooledObjects();
            }

            members.Clear();
            filteredMembers.Clear();

            if (autoUpdateToggle != null)
                autoUpdateToggle.isOn = false;

            // The inspector is pooled and reused: clear per-instance state so
            // the next inspection starts clean (the scope filter dictionary
            // would otherwise throw "key already added" on rebuild).
            scopeFilterButtons.Clear();
            memberTypeToggles.Clear();
            refreshWanted = true;
            nameFilter = null;
            scopeFlagsFilter = BindingFlags.Default;
            memberFilter = MemberFilter.All;
            lastNameFilter = null;
            lastFlagsFilter = BindingFlags.Default;
            lastMemberFilter = MemberFilter.All;

            base.OnReturnToPool();
        }

        // Setting target

        private void SetTarget(object target)
        {
            string prefix;
            if (StaticOnly)
            {
                Target = null;
                TargetType = target as Type;
                prefix = "[S]";

                if (makeGenericButton != null)
                    makeGenericButton.GameObject.SetActive(TargetType.IsGenericTypeDefinition);
            }
            else
            {
                TargetType = target.GetActualType();
                prefix = "[R]";
            }

            // Setup main labels and tab text
            TabButtonText = $"{prefix} {SignatureHighlighter.Parse(TargetType, false)}";
            Tab.TabText.text = TabButtonText;
            nameText.text = SignatureHighlighter.Parse(TargetType, true);

            string asmText;
            if (TargetType.Assembly is System.Reflection.Emit.AssemblyBuilder || string.IsNullOrEmpty(TargetType.Assembly.Location))
            {
                asmText = $"{TargetType.Assembly.GetName().Name} <color=grey><i>(in memory)</i></color>";
            }
            else
            {
                asmText = Path.GetFileName(TargetType.Assembly.Location);
            }
            assemblyText.text = $"<color=grey>Assembly:</color> {asmText}";

            // Get cache members

            this.members = CacheMemberFactory.GetCacheMembers(TargetType, this);

            // reset filters

            if (filterInputField != null)
                filterInputField.Text = string.Empty;

            SetFilter(string.Empty, StaticOnly ? BindingFlags.Static : BindingFlags.Default);

            if (scopeFilterButtons.ContainsKey(BindingFlags.Default))
                scopeFilterButtons[BindingFlags.Default].GameObject.SetActive(!StaticOnly);
            if (scopeFilterButtons.ContainsKey(BindingFlags.Instance))
                scopeFilterButtons[BindingFlags.Instance].GameObject.SetActive(!StaticOnly);

            foreach (Toggle toggle in memberTypeToggles)
                toggle.isOn = true;

            refreshWanted = true;
        }

        // Updating

        public override void Update()
        {
            if (!this.IsActive)
                return;

            // check filter changes or force-refresh
            if (refreshWanted || nameFilter != lastNameFilter || scopeFlagsFilter != lastFlagsFilter || lastMemberFilter != memberFilter)
            {
                lastNameFilter = nameFilter;
                lastFlagsFilter = scopeFlagsFilter;
                lastMemberFilter = memberFilter;

                FilterMembers();
                MemberScrollPool?.Refresh(true, true);
                refreshWanted = false;
            }

            // Repeating once-per-second updates while the toggle is on.
            timeOfLastAutoUpdate += 0.016f;
            if (timeOfLastAutoUpdate >= 1f)
            {
                timeOfLastAutoUpdate = 0f;

                if (AutoUpdateWanted)
                    UpdateDisplayedMembers();
            }
        }

        // Filtering

        public void SetFilter(string name, BindingFlags flags)
        {
            this.nameFilter = name;

            if (flags != scopeFlagsFilter)
            {
                if (scopeFilterButtons.ContainsKey(scopeFlagsFilter))
                    scopeFilterButtons[scopeFlagsFilter].Button.normalColor = disabledButtonColor;

                this.scopeFlagsFilter = flags;

                if (scopeFilterButtons.ContainsKey(scopeFlagsFilter))
                    scopeFilterButtons[scopeFlagsFilter].Button.normalColor = enabledButtonColor;
            }
        }

        void FilterMembers()
        {
            filteredMembers.Clear();

            for (int i = 0; i < members.Count; i++)
            {
                CacheMember member = members[i];

                if (scopeFlagsFilter != BindingFlags.Default)
                {
                    if (scopeFlagsFilter == BindingFlags.Instance && member.IsStatic
                        || scopeFlagsFilter == BindingFlags.Static && !member.IsStatic)
                        continue;
                }

                if ((member is CacheMethod && !memberFilter.HasFlag(MemberFilter.Method))
                    || (member is CacheField && !memberFilter.HasFlag(MemberFilter.Field))
                    || (member is CacheProperty && !memberFilter.HasFlag(MemberFilter.Property))
                    || (member is CacheConstructor && !memberFilter.HasFlag(MemberFilter.Constructor)))
                    continue;

                if (!string.IsNullOrEmpty(nameFilter) && !member.NameForFiltering.ContainsIgnoreCase(nameFilter))
                    continue;

                filteredMembers.Add(member);
            }
        }

        void UpdateDisplayedMembers()
        {
            foreach (CacheMember member in members)
            {
                if (member.ShouldAutoEvaluate && member.CellView != null)
                {
                    member.Evaluate();
                    member.SetDataToCell(member.CellView);
                }
            }
        }

        // Member cells

        public void OnCellBorrowed(CacheMemberCell cell)
        {
            cell.BuildUI();
        }

        public void SetCell(CacheMemberCell cell, int index)
        {
            CacheObjectControllerHelper.SetCell(cell, index, filteredMembers, null);
        }

        // UI listeners

        void OnUpdateClicked()
        {
            UpdateDisplayedMembers();
        }

        public void OnSetNameFilter(string name)
        {
            SetFilter(name, scopeFlagsFilter);
        }

        public void OnSetFlags(BindingFlags flags)
        {
            SetFilter(nameFilter, flags);
        }

        void OnMemberTypeToggled(MemberFilter flag, bool val)
        {
            if (!val)
                memberFilter &= ~flag;
            else
                memberFilter |= flag;
        }

        void OnCopyClicked()
        {
            ClipboardPanel.Copy(this.Target ?? this.TargetType);
        }

        // UI Construction

        public override UIObject CreateContent(UIObject parent)
        {
            UIRoot = new UIObject("ReflectionInspector", parent);
            UIRoot.Rect = new UIRect(0, 0, 1880, 1000);

            // Class name row
            var topRow = new UIObject("TopRow", UIRoot);
            topRow.Rect = new UIRect(4, 4, 1872, 34);

            nameText = UIFactory.CreateLabel(topRow, "VisibleTitle", "NotSet", TextAnchor.MiddleLeft);
            nameText.gameObject.Rect = new UIRect(4, 2, 1000, 30);
            nameText.fontSize = 17;

            makeGenericButton = UIFactory.CreateButton(topRow, "MakeGenericButton", "Construct Generic", new Color(0.2f, 0.3f, 0.2f));
            makeGenericButton.GameObject.Rect = new UIRect(1020, 4, 180, 26);
            makeGenericButton.GameObject.SetActive(false);

            copyButton = UIFactory.CreateButton(topRow, "CopyButton", "Copy to Clipboard", new Color(0.2f, 0.2f, 0.2f, 1));
            copyButton.GameObject.Rect = new UIRect(1210, 4, 200, 26);
            copyButton.Button.textColor = Color.Yellow;
            copyButton.OnClick += OnCopyClicked;

            // Assembly row
            var asmRow = new UIObject("AssemblyRow", UIRoot);
            asmRow.Rect = new UIRect(4, 42, 1872, 26);

            assemblyText = UIFactory.CreateLabel(asmRow, "AssemblyLabel", "not set", TextAnchor.MiddleLeft);
            assemblyText.gameObject.Rect = new UIRect(4, 0, 1700, 26);

            // Content
            ContentRoot = new UIObject("ContentRoot", UIRoot);
            ContentRoot.Rect = new UIRect(4, 72, 1872, 920);

            ConstructFirstRow(ContentRoot);
            ConstructSecondRow(ContentRoot);

            // Member scroll pool (below the filter rows with a small gap)
            MemberScrollPool = UIFactory.CreateScrollPool<CacheMemberCell>(ContentRoot, "MemberList", out _, out _);
            MemberScrollPool.Viewport.Rect = new UIRect(2, 100, 1868, 816);
            MemberScrollPool.Content.Rect = new UIRect(0, 0, 1868, 844);
            MemberScrollPool.CellHeight = 32f;
            MemberScrollPool.Initialize();
            MemberScrollPool.SetDataSource(this);

            return UIRoot;
        }

        // First row

        void ConstructFirstRow(UIObject parent)
        {
            var rowObj = new UIObject("FirstRow", parent);
            rowObj.Rect = new UIRect(2, 2, 1868, 28);

            Text nameLabel = UIFactory.CreateLabel(rowObj, "NameFilterLabel", "Filter names:", TextAnchor.MiddleLeft, Color.Gray);
            nameLabel.gameObject.Rect = new UIRect(0, 1, 100, 26);

            filterInputField = UIFactory.CreateInputField(rowObj, "NameFilterInput", "...");
            filterInputField.GameObject.Rect = new UIRect(110, 1, 400, 26);
            filterInputField.OnValueChanged += OnSetNameFilter;

            ButtonRef updateButton = UIFactory.CreateButton(rowObj, "UpdateButton", "Update displayed values", new Color(0.22f, 0.28f, 0.22f));
            updateButton.GameObject.Rect = new UIRect(530, 1, 220, 26);
            updateButton.OnClick += OnUpdateClicked;

            var toggleObj = UIFactory.CreateToggle(rowObj, "AutoUpdateToggle", out autoUpdateToggle, out Text toggleText);
            toggleObj.Rect = new UIRect(770, 3, 24, 22);
            toggleText.gameObject.Rect = new UIRect(800, 1, 130, 26);
            toggleText.text = "Auto-update";
        }

        // Second row

        void ConstructSecondRow(UIObject parent)
        {
            var rowObj = new UIObject("SecondRow", parent);
            rowObj.Rect = new UIRect(2, 34, 1868, 28);

            Text scopeLabel = UIFactory.CreateLabel(rowObj, "ScopeLabel", "Scope:", TextAnchor.MiddleLeft, Color.Gray);
            scopeLabel.gameObject.Rect = new UIRect(0, 1, 70, 26);

            // Lay out sequentially so each control's real width reserves space
            // and the Property/Method labels never overflow into the next
            // toggle.
            int x = 80;
            x = AddScopeFilterButton(rowObj, BindingFlags.Default, x, true);
            x = AddScopeFilterButton(rowObj, BindingFlags.Instance, x);
            x = AddScopeFilterButton(rowObj, BindingFlags.Static, x) + 15;

            x = AddMemberTypeToggle(rowObj, MemberTypes.Property, x, 100) + 6;
            x = AddMemberTypeToggle(rowObj, MemberTypes.Field, x, 70) + 6;
            x = AddMemberTypeToggle(rowObj, MemberTypes.Method, x, 100) + 6;
            AddMemberTypeToggle(rowObj, MemberTypes.Constructor, x, 120);
        }

        int AddScopeFilterButton(UIObject parent, BindingFlags flags, int x, bool setAsActive = false)
        {
            string lbl = flags == BindingFlags.Default ? "All" : flags.ToString();
            Color color = setAsActive ? enabledButtonColor : disabledButtonColor;

            ButtonRef button = UIFactory.CreateButton(parent, "Filter_" + flags, lbl, color);
            // Auto-size the button to its label ("Instance", "Property"...).
            var sb = new StringBuilder(lbl);
            float textW = Menumancer.hud.Text.GetStringSpace(sb, 0.6f, null, 0);
            int w = Math.Max(60, (int)textW + 20);
            button.GameObject.Rect = new UIRect(x, 1, w, 26);
            scopeFilterButtons.Add(flags, button);

            button.OnClick += () => { OnSetFlags(flags); };
            return x + w + 6;
        }

        int AddMemberTypeToggle(UIObject parent, MemberTypes type, int x, int width)
        {
            var toggleObj = UIFactory.CreateToggle(parent, "Toggle_" + type, out Toggle toggle, out Text toggleText);
            toggleObj.Rect = new UIRect(x, 3, 24, 22);
            toggleText.gameObject.Rect = new UIRect(x + 28, 1, width - 28, 26);
            toggleText.text = type.ToString();
            toggleText.fontSize = 13;

            MemberFilter flag = type switch
            {
                MemberTypes.Method => MemberFilter.Method,
                MemberTypes.Property => MemberFilter.Property,
                MemberTypes.Field => MemberFilter.Field,
                MemberTypes.Constructor => MemberFilter.Constructor,
                _ => throw new NotImplementedException()
            };

            toggle.OnValueChanged += (bool val) => { OnMemberTypeToggled(flag, val); };

            memberTypeToggles.Add(toggle);
            return x + width + 6;
        }
    }
}
