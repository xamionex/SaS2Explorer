using System.Reflection;
using SaS2Explorer.UI;
using SaS2Explorer.Utility;
using Color = Common.Color;

namespace SaS2Explorer.CacheObject.IValues
{
    public class InteractiveValueStruct : InteractiveValue
    {
        #region Struct cache / wrapper

        public class StructInfo
        {
            public bool IsSupported;
            public FieldInfo[] Fields;

            public StructInfo(bool isSupported, FieldInfo[] fields)
            {
                IsSupported = isSupported;
                Fields = fields;
            }

            public void SetValue(object instance, string input, int fieldIndex)
            {
                FieldInfo field = Fields[fieldIndex];

                object val;
                if (field.FieldType == typeof(string))
                    val = input;
                else
                {
                    if (!ParseUtility.TryParse(input, field.FieldType, out val, out Exception ex))
                    {
                        ExplorerCore.LogWarning("Unable to parse input!");
                        if (ex != null) ExplorerCore.Log(ex.ReflectionExToString());
                        return;
                    }
                }

                field.SetValue(instance, val);
            }

            public string GetValue(object instance, int fieldIndex)
            {
                FieldInfo field = Fields[fieldIndex];
                object value = field.GetValue(instance);
                return ParseUtility.ToStringForInput(value, field.FieldType);
            }
        }

        private static readonly Dictionary<string, StructInfo> typeSupportCache = new();

        private const BindingFlags INSTANCE_FLAGS = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private const string SYSTEM_VOID = "System.Void";

        public static bool SupportsType(Type type)
        {
            if (!type.IsValueType || string.IsNullOrEmpty(type.AssemblyQualifiedName) || type.FullName == SYSTEM_VOID)
                return false;

            if (typeSupportCache.TryGetValue(type.AssemblyQualifiedName, out StructInfo info))
                return info.IsSupported;

            bool supported = false;

            FieldInfo[] fields = type.GetFields(INSTANCE_FLAGS);
            if (fields.Length > 0)
            {
                if (fields.Any(it => !ParseUtility.CanParse(it.FieldType)))
                {
                    supported = false;
                    info = new StructInfo(supported, null);
                }
                else
                {
                    supported = true;
                    info = new StructInfo(supported, fields);
                }
            }

            typeSupportCache.Add(type.AssemblyQualifiedName, info);

            return supported;
        }

        #endregion

        public object RefInstance;

        public StructInfo CurrentInfo;
        private Type lastStructType;

        private ButtonRef applyButton;
        private readonly List<UIObject> fieldRows = new();
        private readonly List<InputFieldRef> inputFields = new();
        private readonly List<Text> labels = new();

        public override void OnBorrowed(CacheObjectBase owner)
        {
            base.OnBorrowed(owner);

            if (applyButton?.GameObject != null)
                applyButton.GameObject.SetActive(owner.CanWrite);
        }

        // Setting value from owner to this

        public override void SetValue(object value)
        {
            RefInstance = value;

            Type type = RefInstance.GetType();

            if (type != lastStructType)
            {
                CurrentInfo = typeSupportCache[type.AssemblyQualifiedName];
                SetupUIForType();
                lastStructType = type;
            }

            for (int i = 0; i < CurrentInfo.Fields.Length; i++)
            {
                inputFields[i].Text = CurrentInfo.GetValue(RefInstance, i);
            }
        }

        private void OnApplyClicked()
        {
            try
            {
                for (int i = 0; i < CurrentInfo.Fields.Length; i++)
                {
                    CurrentInfo.SetValue(RefInstance, inputFields[i].Text, i);
                }

                CurrentOwner.SetUserValue(RefInstance);
            }
            catch (Exception ex)
            {
                ExplorerCore.LogWarning("Exception setting value: " + ex);
            }
        }

        // UI Setup for type

        private void SetupUIForType()
        {
            for (int i = 0; i < CurrentInfo.Fields.Length || i <= inputFields.Count; i++)
            {
                if (i >= CurrentInfo.Fields.Length)
                {
                    if (i >= inputFields.Count)
                        break;

                    fieldRows[i].SetActive(false);
                    continue;
                }

                if (i >= inputFields.Count)
                    AddEditorRow();

                fieldRows[i].SetActive(true);

                string label = SignatureHighlighter.Parse(CurrentInfo.Fields[i].FieldType, false);
                label += $" <color={SignatureHighlighter.FIELD_INSTANCE}>{CurrentInfo.Fields[i].Name}</color>:";
                labels[i].text = label;
            }
        }

        private void AddEditorRow()
        {
            UIObject row = new UIObject("HoriGroup", UIRoot);
            row.Rect = new UIRect(4, 4 + fieldRows.Count * 30, 1392, 26);

            fieldRows.Add(row);

            Text label = UIFactory.CreateLabel(row, "Label", "notset", TextAnchor.MiddleLeft);
            label.gameObject.Rect = new UIRect(0, 0, 400, 26);
            labels.Add(label);

            InputFieldRef input = UIFactory.CreateInputField(row, "InputField", "...");
            input.GameObject.Rect = new UIRect(420, 0, 700, 26);
            inputFields.Add(input);

            // Apply goes below the rows; move it after each new row.
            if (applyButton != null)
            {
                applyButton.GameObject.Rect = new UIRect(4, 4 + fieldRows.Count * 30 + 4, 175, 26);
                UIRoot.Rect = new UIRect(UIRoot.Rect.X, UIRoot.Rect.Y, UIRoot.Rect.Width,
                    4 + fieldRows.Count * 30 + 34);
            }
        }

        // UI Construction

        public override UIObject CreateContent(UIObject parent)
        {
            UIRoot = new UIObject("InteractiveValueStruct", parent);
            UIRoot.Rect = new UIRect(0, 0, 1400, 60);

            applyButton = UIFactory.CreateButton(UIRoot, "ApplyButton", "Apply", new Color(0.2f, 0.27f, 0.2f));
            applyButton.GameObject.Rect = new UIRect(4, 4, 175, 26);
            applyButton.OnClick += OnApplyClicked;

            return UIRoot;
        }
    }
}
