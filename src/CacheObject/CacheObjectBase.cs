using System.Collections;
using SaS2Explorer.CacheObject.IValues;
using SaS2Explorer.CacheObject.Views;
using SaS2Explorer.UI;
using SaS2Explorer.Utility;
using Color = Common.Color;

namespace SaS2Explorer.CacheObject
{
    public enum ValueState
    {
        NotEvaluated,
        Exception,
        Boolean,
        Number,
        String,
        Enum,
        Collection,
        Dictionary,
        ValueStruct,
        Color,
        Unsupported
    }

    public abstract class CacheObjectBase
    {
        public ICacheObjectController Owner { get; set; }
        public CacheObjectCell CellView { get; internal set; }

        public object Value { get; protected set; }
        public Type FallbackType { get; protected set; }
        public ValueState State { get; set; }
        public Exception LastException { get; protected set; }
        bool valueIsNull;
        Type currentValueType;

        // InteractiveValues
        public InteractiveValue IValue { get; private set; }
        public Type CurrentIValueType { get; private set; }
        public bool SubContentShowWanted { get; private set; }

        /// <summary>
        /// Height of the expanded editor UI, cached when the editor is built.
        /// Read by scroll pools for row sizing; safe to touch even after the
        /// editor UI has been recycled (unlike IValue.UIRoot).
        /// </summary>
        public float EditorContentHeight { get; private set; } = 250f;

        // UI
        public string NameLabelText { get; protected set; }
        public string NameLabelTextRaw { get; protected set; }
        public string ValueLabelText { get; protected set; }

        // Abstract
        public abstract bool ShouldAutoEvaluate { get; }
        public abstract bool HasArguments { get; }
        public abstract bool CanWrite { get; }

        protected const string NOT_YET_EVAL = "<color=grey>Not yet evaluated</color>";

        public virtual void SetFallbackType(Type fallbackType)
        {
            this.FallbackType = fallbackType;
            this.ValueLabelText = GetValueLabel();
        }

        public virtual void SetView(CacheObjectCell cellView)
        {
            this.CellView = cellView;
            cellView.Occupant = this;
        }

        public virtual void UnlinkFromView()
        {
            if (this.CellView == null)
                return;

            this.CellView.Occupant = null;
            this.CellView = null;

            if (this.IValue != null)
                this.IValue.UIRoot.SetActive(false);
        }

        public virtual void ReleasePooledObjects()
        {
            if (this.IValue != null)
                ReleaseIValue();

            if (this.CellView != null)
                UnlinkFromView();
        }

        // Updating and applying values

        // The only method which sets the CacheObjectBase.Value
        public virtual void SetValueFromSource(object value)
        {
            this.Value = value;

            ProcessOnEvaluate();

            if (this.IValue != null)
            {
                if (SubContentShowWanted)
                    this.IValue.SetValue(Value);
                else
                    IValue.PendingValueWanted = true;
            }
        }

        public void SetUserValue(object value)
        {
            value = value.TryCast(FallbackType);

            TrySetUserValue(value);

            if (CellView != null)
                SetDataToCell(CellView);

            // If the owner's ParentCacheObject is set, we are setting the value of an inspected struct.
            // Set the inspector target as the value back to that parent.
            if (Owner.ParentCacheObject != null)
                Owner.ParentCacheObject.SetUserValue(Owner.Target);
        }

        public abstract void TrySetUserValue(object value);

        protected virtual void ProcessOnEvaluate()
        {
            ValueState prevState = State;

            if (LastException != null)
            {
                valueIsNull = true;
                currentValueType = FallbackType;
                State = ValueState.Exception;
            }
            else if (Value.IsNullOrDestroyed())
            {
                valueIsNull = true;
                State = GetStateForType(FallbackType);
            }
            else
            {
                valueIsNull = false;
                State = GetStateForType(Value.GetActualType());
            }

            if (IValue != null)
            {
                // If we changed states (always needs IValue change)
                // or if the value is null, and the fallback type isnt string (we always want to edit strings).
                if (State != prevState || (State != ValueState.String && State != ValueState.Exception && Value.IsNullOrDestroyed()))
                {
                    // never release the args editor on a state change: methods
                    // go NotEvaluated -> Number when they evaluate, and that
                    // would destroy the editor the user is typing in.
                    if (IValue is not InteractiveArgs)
                    {
                        ReleaseIValue();
                        SubContentShowWanted = false;
                    }
                }
            }

            // Set label text
            this.ValueLabelText = GetValueLabel();
        }

        public ValueState GetStateForType(Type type)
        {
            if (currentValueType == type && (State != ValueState.Exception || LastException != null))
                return State;

            currentValueType = type;
            if (type == typeof(bool))
                return ValueState.Boolean;
            else if (type.IsPrimitive || type == typeof(decimal))
                return ValueState.Number;
            else if (type == typeof(string))
                return ValueState.String;
            else if (type.IsEnum)
                return ValueState.Enum;
            else if (type == typeof(Color))
                return ValueState.Color;
            else if (InteractiveValueStruct.SupportsType(type))
                return ValueState.ValueStruct;
            else if (ReflectionUtility.IsDictionary(type))
                return ValueState.Dictionary;
            else if (ReflectionUtility.IsEnumerable(type))
                return ValueState.Collection;
            else
                return ValueState.Unsupported;
        }

        protected string GetValueLabel()
        {
            string label = string.Empty;

            switch (State)
            {
                case ValueState.NotEvaluated:
                    return $"<i>{NOT_YET_EVAL} ({SignatureHighlighter.Parse(FallbackType, true)})</i>";

                case ValueState.Exception:
                    return $"<i><color=#eb4034>{LastException.ReflectionExToString()}</color></i>";

                // bool and number dont want the label for the value at all
                case ValueState.Boolean:
                case ValueState.Number:
                    return null;

                // and valuestruct also doesnt want it if we can parse it
                case ValueState.ValueStruct:
                    if (ParseUtility.CanParse(currentValueType))
                        return null;
                    break;

                // string wants it trimmed to max 200 chars
                case ValueState.String:
                    if (!valueIsNull)
                        return $"\"{ToStringUtility.PruneString(Value as string, 200, 5)}\"";
                    break;

                // try to prefix the count of the collection for lists and dicts
                case ValueState.Collection:
                    if (!valueIsNull)
                    {
                        if (Value is IList iList)
                            label = $"[{iList.Count}] ";
                        else if (Value is ICollection iCol)
                            label = $"[{iCol.Count}] ";
                        else
                            label = "[?] ";
                    }
                    break;

                case ValueState.Dictionary:
                    if (!valueIsNull)
                    {
                        if (Value is IDictionary iDict)
                            label = $"[{iDict.Count}] ";
                        else
                            label = "[?] ";
                    }
                    break;
            }

            // Cases which dont return will append to ToStringWithType

            return label += ToStringUtility.ToStringWithType(Value, FallbackType, true);
        }

        // Setting cell state from our model

        /// <summary>Return false if SetCell should abort, true if it should continue.</summary>
        protected abstract bool TryAutoEvaluateIfUnitialized(CacheObjectCell cell);

        public virtual void SetDataToCell(CacheObjectCell cell)
        {
            cell.NameLabel.text = NameLabelText;
            if (cell.HiddenNameLabel != null)
                cell.HiddenNameLabel.text = NameLabelTextRaw ?? string.Empty;
            cell.ValueLabel.gameObject.SetActive(true);

            cell.SubContentHolder.SetActive(SubContentShowWanted);
            if (IValue != null)
            {
                IValue.UIRoot.SetActive(true);
                IValue.UIRoot.parent = cell.SubContentHolder;
            }

            bool evaluated = TryAutoEvaluateIfUnitialized(cell);

            if (cell.CopyButton != null)
            {
                bool canCopy = State != ValueState.NotEvaluated && State != ValueState.Exception;
                cell.CopyButton.GameObject.SetActive(canCopy);
                cell.PasteButton.GameObject.SetActive(canCopy && this.CanWrite);
            }

            if (!evaluated)
                return;

            // The following only executes if the object has evaluated.
            // For members and properties with args, they will return by default now.

            switch (State)
            {
                case ValueState.Exception:
                    SetValueState(cell, new(true, subContentButtonActive: true));
                    break;
                case ValueState.Boolean:
                    SetValueState(cell, new(false, toggleActive: true, applyActive: CanWrite));
                    break;
                case ValueState.Number:
                    SetValueState(cell, new(false, typeLabelActive: true, inputActive: true, applyActive: CanWrite));
                    break;
                case ValueState.String:
                    if (valueIsNull)
                        SetValueState(cell, new(true, subContentButtonActive: true));
                    else
                        SetValueState(cell, new(true, false, SignatureHighlighter.StringOrange, subContentButtonActive: true));
                    break;
                case ValueState.Enum:
                    SetValueState(cell, new(true, subContentButtonActive: CanWrite));
                    break;
                case ValueState.Color:
                case ValueState.ValueStruct:
                    if (ParseUtility.CanParse(currentValueType))
                        SetValueState(cell, new(false, false, null, true, false, true, CanWrite, true, true));
                    else
                        SetValueState(cell, new(true, inspectActive: true, subContentButtonActive: true));
                    break;
                case ValueState.Collection:
                case ValueState.Dictionary:
                    SetValueState(cell, new(true, inspectActive: !valueIsNull, subContentButtonActive: !valueIsNull));
                    break;
                case ValueState.Unsupported:
                    SetValueState(cell, new(true, inspectActive: !valueIsNull));
                    break;
            }

            cell.RefreshSubcontentButton();
        }

        protected virtual void SetValueState(CacheObjectCell cell, ValueStateArgs args)
        {
            // main value label
            if (args.valueActive)
            {
                cell.ValueLabel.text = ValueLabelText;
                cell.ValueLabel.color = args.valueColor;
            }
            else
                cell.ValueLabel.text = "";

            // toggle for bools
            cell.Toggle.gameObject.SetActive(args.toggleActive);
            if (cell.ToggleText != null)
                cell.ToggleText.gameObject.SetActive(args.toggleActive);
            if (args.toggleActive)
            {
                cell.Toggle.interactable = CanWrite;
                cell.Toggle.isOn = (bool)Value;
                cell.ToggleText.text = Value.ToString();
            }

            // inputfield for numbers
            cell.InputField.GameObject.SetActive(args.inputActive);
            if (args.inputActive)
            {
                cell.InputField.Text = ParseUtility.ToStringForInput(Value, currentValueType);
                cell.InputField.InputField.interactable = CanWrite;
            }

            // apply for bool and numbers
            cell.ApplyButton.GameObject.SetActive(args.applyActive);

            // Inspect button only if last value not null.
            if (cell.InspectButton != null)
                cell.InspectButton.GameObject.SetActive(args.inspectActive && !valueIsNull);

            // set subcontent button if needed, and for null strings and exceptions
            cell.SubContentButton.GameObject.SetActive(
                args.subContentButtonActive
                && (!valueIsNull || State == ValueState.String || State == ValueState.Exception));
        }

        // CacheObjectCell Apply

        public virtual void OnCellApplyClicked()
        {
            if (State == ValueState.Boolean)
                SetUserValue(this.CellView.Toggle.isOn);
            else
            {
                if (ParseUtility.TryParse(CellView.InputField.Text, currentValueType, out object value, out Exception ex))
                {
                    SetUserValue(value);
                }
                else
                {
                    ExplorerCore.LogWarning("Unable to parse input!");
                    if (ex != null)
                        ExplorerCore.Log(ex.ReflectionExToString());
                }
            }

            SetDataToCell(this.CellView);
        }

        // IValues

        public virtual void OnCellSubContentToggle()
        {
            try
            {
                if (CellView == null)
                    return;

                if (this.IValue == null)
                {
                    // Methods/ctors with arguments use the argument editor
                    // instead of a value editor.
                    if (this is CacheMember cm && cm.HasArguments)
                    {
                        IValue = new InteractiveArgs();
                        CurrentIValueType = typeof(InteractiveArgs);

                        IValue.OnBorrowed(this);
                        if (IValue.UIRoot == null)
                            IValue.CreateContent(CellView.SubContentHolder);
                        ((InteractiveArgs)IValue).BuildRows();
                        IValue.UIRoot.parent = CellView.SubContentHolder;
                        IValue.UIRoot.SetActive(true);
                        CellView.SubContentHolder.SetActive(true);
                        SubContentShowWanted = true;

                        // Cache the editor height for row sizing.
                        if (IValue.UIRoot != null)
                        {
                            EditorContentHeight = Math.Max(30f, IValue.UIRoot.Rect.Height);
                            CellView.SubContentHolder.Rect = new UIRect(
                                CellView.SubContentHolder.Rect.X,
                                CellView.SubContentHolder.Rect.Y,
                                CellView.SubContentHolder.Rect.Width,
                                (int)EditorContentHeight);
                        }
                    }
                    else
                    {
                        Type ivalueType = InteractiveValue.GetIValueTypeForState(State);

                        if (ivalueType == null)
                            return;

                        IValue = (InteractiveValue)Pool.Borrow(ivalueType);
                        CurrentIValueType = ivalueType;

                        IValue.OnBorrowed(this);
                        // Build the editor UI once (the pool does not create it).
                        if (IValue.UIRoot == null)
                            IValue.CreateContent(CellView.SubContentHolder);
                        IValue.UIRoot.parent = CellView.SubContentHolder;
                        IValue.SetValue(this.Value);
                        IValue.UIRoot.SetActive(true);
                        CellView.SubContentHolder.SetActive(true);
                        SubContentShowWanted = true;

                        // Cache the editor height for row sizing, then size the
                        // holder to exactly fit it (no dead space).
                        if (IValue.UIRoot != null)
                        {
                            EditorContentHeight = Math.Max(30f, IValue.UIRoot.Rect.Height);
                            CellView.SubContentHolder.Rect = new UIRect(
                                CellView.SubContentHolder.Rect.X,
                                CellView.SubContentHolder.Rect.Y,
                                CellView.SubContentHolder.Rect.Width,
                                (int)EditorContentHeight);
                        }
                    }

                    // update our cell after creating the ivalue (the value may have updated, make sure its consistent)
                    this.ProcessOnEvaluate();
                    this.SetDataToCell(this.CellView);
                }
                else
                {
                    SubContentShowWanted = !SubContentShowWanted;
                    CellView.SubContentHolder.SetActive(SubContentShowWanted);

                    if (SubContentShowWanted && IValue.PendingValueWanted)
                    {
                        IValue.PendingValueWanted = false;
                        this.ProcessOnEvaluate();
                        this.SetDataToCell(this.CellView);
                        IValue.SetValue(this.Value);
                    }
                }

                CellView.RefreshSubcontentButton();

                // Recompute row heights so the expanded editor is visible.
                if (Owner is Inspectors.ReflectionInspector inspector)
                    inspector.MemberScrollPool?.Refresh(false, false);
            }
            catch (Exception ex)
            {
                ExplorerCore.LogWarning($"Exception toggling subcontent: {ex}");
                SubContentShowWanted = false;
                if (CellView != null)
                    CellView.SubContentHolder?.SetActive(false);
            }
        }

        public virtual void ReleaseIValue()
        {
            if (IValue == null)
                return;

            IValue.ReleaseFromOwner();
            Pool.Return(CurrentIValueType, IValue);

            IValue = null;
        }

        // Value state args helper

        public struct ValueStateArgs
        {
            public static ValueStateArgs Default { get; } = new(true);

            public Color valueColor;
            public bool valueActive, valueRichText, typeLabelActive, toggleActive, inputActive, applyActive, inspectActive, subContentButtonActive;

            public ValueStateArgs(bool valueActive = true,
                bool valueRichText = true,
                Color? valueColor = null,
                bool typeLabelActive = false,
                bool toggleActive = false,
                bool inputActive = false,
                bool applyActive = false,
                bool inspectActive = false,
                bool subContentButtonActive = false)
            {
                this.valueActive = valueActive;
                this.valueRichText = valueRichText;
                this.valueColor = valueColor == null ? Color.White : (Color)valueColor;
                this.typeLabelActive = typeLabelActive;
                this.toggleActive = toggleActive;
                this.inputActive = inputActive;
                this.applyActive = applyActive;
                this.inspectActive = inspectActive;
                this.subContentButtonActive = subContentButtonActive;
            }
        }
    }
}
