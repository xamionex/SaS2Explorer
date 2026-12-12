using SaS2Explorer.UI;
using SaS2Explorer.UI.Panels;
using SaS2Explorer.Utility;
using Color = Common.Color;

namespace SaS2Explorer.ObjectExplorer
{
    /// <summary>
    /// Object explorer UI: search for game entities, singletons, or classes,
    /// then inspect the results. Game-native port of the UnityExplorer
    /// ObjectSearch.
    /// </summary>
    public class ObjectSearch
    {
        public ObjectExplorerPanel Parent { get; }

        public ObjectSearch(ObjectExplorerPanel parent)
        {
            Parent = parent;
        }

        private SearchContext context = SearchContext.Entity;
        private EntityFilter entityFilter = EntityFilter.Any;
        private string desiredTypeInput;

        private ScrollPool<SearchResultCell> resultsScrollPool;
        private List<object> currentResults = new();

        private UIObject uiRoot;
        private InputFieldRef nameInputField;
        private Text resultsLabel;
        private Dropdown contextDropdown;
        private Dropdown entityDropdown;

        public List<object> GetEntries() => currentResults;

        public void DoSearch()
        {
            if (context == SearchContext.Singleton)
                currentResults = SearchProvider.InstanceSearch(desiredTypeInput).ToList();
            else if (context == SearchContext.Class)
                currentResults = SearchProvider.ClassSearch(desiredTypeInput);
            else
                currentResults = SearchProvider.EntitySearch(nameInputField.Text, entityFilter);

            resultsScrollPool?.Refresh(true, true);

            if (resultsLabel != null)
                resultsLabel.text = $"{currentResults.Count} results";
        }

        public void Update()
        {
            // no per-frame work needed in the game port
        }

        // UI Callbacks

        private void OnContextDropdownChanged(int value)
        {
            context = (SearchContext)value;
            entityDropdown.GameObject.SetActive(context == SearchContext.Entity);
            DoSearch();
        }

        private void OnEntityFilterChanged(int value)
        {
            entityFilter = (EntityFilter)value;
            DoSearch();
        }

        private void OnTypeInputChanged(string val)
        {
            desiredTypeInput = val;
        }

        private void OnNameInputChanged(string val)
        {
            DoSearch();
        }

        public void SetCell(SearchResultCell cell, int index)
        {
            if (index >= currentResults.Count)
            {
                cell.Disable();
                return;
            }

            string text;
            if (context == SearchContext.Class)
            {
                Type type = currentResults[index] as Type;
                text = $"{SignatureHighlighter.Parse(type, true)} <color=grey><i>({type.Assembly.GetName().Name})</i></color>";
            }
            else
                text = ToStringUtility.ToStringWithType(currentResults[index], currentResults[index]?.GetActualType());

            cell.Button.Text = text;
            cell.CurrentDataIndex = index;
            cell.SetClickAction(() => OnCellClicked(index));
        }

        public void OnCellBorrowed(SearchResultCell cell)
        {
            cell.CreateContent(cell.UIRoot);
        }

        public int ItemCount => currentResults.Count;

        public float GetItemHeight(int index) => 0f;


        private void OnCellClicked(int dataIndex)
        {
            if (dataIndex < 0 || dataIndex >= currentResults.Count) return;

            if (context == SearchContext.Class)
                InspectorManager.Inspect(currentResults[dataIndex] as Type);
            else
                InspectorManager.Inspect(currentResults[dataIndex]);
        }

        public void ConstructUI(UIObject parent)
        {
            uiRoot = new UIObject("ObjectSearch", parent);
            uiRoot.Rect = new UIRect(0, 0, 1880, 1000);

            // Search context row
            var contextGroup = new UIObject("SearchContextRow", uiRoot);
            contextGroup.Rect = new UIRect(4, 4, 1872, 30);

            Text contextLbl = UIFactory.CreateLabel(contextGroup, "SearchContextLabel", "Searching for:",
                TextAnchor.MiddleLeft);
            contextLbl.gameObject.Rect = new UIRect(0, 2, 130, 26);

            var contextDropObj = UIFactory.CreateDropdown(contextGroup, "ContextDropdown", out contextDropdown,
                "Entity", ["Entity", "Singleton", "Class"]);
            contextDropObj.Rect = new UIRect(140, 2, 260, 26);
            contextDropdown.OnValueChanged += OnContextDropdownChanged;

            // Entity filter row
            var entityRow = new UIObject("EntityFilterRow", uiRoot);
            entityRow.Rect = new UIRect(420, 4, 600, 30);

            Text entityLbl = UIFactory.CreateLabel(entityRow, "EntityLabel", "Type:", TextAnchor.MiddleLeft);
            entityLbl.gameObject.Rect = new UIRect(0, 2, 60, 26);

            var entityDropObj = UIFactory.CreateDropdown(entityRow, "EntityFilterDropdown", out entityDropdown,
                "Any", ["Any", "Character", "Player", "Particle", "Manager"]);
            entityDropObj.Rect = new UIRect(70, 2, 220, 26);
            entityDropdown.OnValueChanged += OnEntityFilterChanged;

            // Type / class input row
            var classInputRow = new UIObject("ClassRow", uiRoot);
            classInputRow.Rect = new UIRect(4, 40, 1872, 30);

            Text classLbl = UIFactory.CreateLabel(classInputRow, "ClassLabel", "Type filter:", TextAnchor.MiddleLeft);
            classLbl.gameObject.Rect = new UIRect(0, 2, 110, 26);

            InputFieldRef classInputField = UIFactory.CreateInputField(classInputRow, "ClassInput", "...");
            classInputField.GameObject.Rect = new UIRect(120, 2, 700, 26);
            classInputField.OnValueChanged += OnTypeInputChanged;

            // Name filter input
            var nameInputRow = new UIObject("NameRow", uiRoot);
            nameInputRow.Rect = new UIRect(4, 76, 1872, 30);

            Text nameLbl = UIFactory.CreateLabel(nameInputRow, "NameFilterLabel", "Name contains:",
                TextAnchor.MiddleLeft);
            nameLbl.gameObject.Rect = new UIRect(0, 2, 130, 26);

            nameInputField = UIFactory.CreateInputField(nameInputRow, "NameFilterInput", "...");
            nameInputField.GameObject.Rect = new UIRect(140, 2, 700, 26);
            nameInputField.OnValueChanged += OnNameInputChanged;

            // Search button
            ButtonRef searchButton = UIFactory.CreateButton(uiRoot, "SearchButton", "Search");
            searchButton.GameObject.Rect = new UIRect(860, 76, 200, 30);
            searchButton.OnClick += DoSearch;

            // Results count label
            resultsLabel = UIFactory.CreateLabel(uiRoot, "ResultsLabel", "0 results", TextAnchor.MiddleCenter);
            resultsLabel.gameObject.Rect = new UIRect(4, 112, 1872, 26);

            // Results scroll pool (right under the results label)
            resultsScrollPool = UIFactory.CreateScrollPool<SearchResultCell>(uiRoot, "ResultsList", out _, out _);
            resultsScrollPool.Viewport.Rect = new UIRect(4, 152, 1872, 840);
            resultsScrollPool.Content.Rect = new UIRect(0, 0, 1872, 852);
            resultsScrollPool.CellHeight = 30f;
            resultsScrollPool.Initialize();
            resultsScrollPool.SetDataSource(new SearchResultDataSource(this));

            DoSearch();
        }
    }

    /// <summary>Data source adapter for the search results pool.</summary>
    public class SearchResultDataSource : ICellPoolDataSource<SearchResultCell>
    {
        private readonly ObjectSearch _search;

        public SearchResultDataSource(ObjectSearch search)
        {
            _search = search;
        }

        public int ItemCount => _search.ItemCount;

        public float GetItemHeight(int index) => 0f;

        public void OnCellBorrowed(SearchResultCell cell)
            => _search.OnCellBorrowed(cell);

        public void SetCell(SearchResultCell cell, int index)
            => _search.SetCell(cell, index);
    }

    public class SearchResultCell : ICell
    {
        public UIObject UIRoot { get; set; }
        public int CurrentDataIndex { get; set; }

        public ButtonRef Button;
        private Action _clickAction;

        public void SetClickAction(Action action)
        {
            if (Button == null) return;
            Button.Button.OnClick -= _clickAction;
            _clickAction = action;
            Button.Button.OnClick += action;
        }

        public void Enable() => UIRoot?.SetActive(true);
        public void Disable() => UIRoot?.SetActive(false);

        public void SetData(int index) { }

        public UIObject CreateContent(UIObject parent)
        {
            UIRoot = parent;
            if (Button != null)
                return UIRoot; // already built

            UIRoot.Rect = new UIRect(0, 0, 1872, 30);

            Button = UIFactory.CreateButton(UIRoot, "ResultButton", "");
            Button.GameObject.Rect = new UIRect(2, 2, 1868, 26);
            Button.Button.textColor = Color.White;
            Button.Button.fontSize = 12;
            return UIRoot;
        }
    }
}
