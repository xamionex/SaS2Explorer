using System.Reflection;
using SaS2Explorer.Utility;
using SaS2Explorer.CacheObject.Views;
using SaS2Explorer.Inspectors;
using SaS2Explorer.UI;
using Color = Common.Color;

namespace SaS2Explorer.CacheObject
{
    public abstract class CacheMember : CacheObjectBase
    {
        public abstract Type DeclaringType { get; }
        public string NameForFiltering { get; protected set; }
        public object DeclaringInstance => IsStatic ? null : (m_declaringInstance ??= Owner.Target.TryCast(DeclaringType));
        private object m_declaringInstance;

        public abstract bool IsStatic { get; }
        public override bool HasArguments => Arguments?.Length > 0 || GenericArguments.Length > 0;
        public ParameterInfo[] Arguments { get; protected set; } = new ParameterInfo[0];
        public Type[] GenericArguments { get; protected set; } = ArgumentUtility.EmptyTypes;

        /// <summary>Raw text the user typed for each argument ("" = empty).</summary>
        public readonly List<string> ArgInputTexts = [];

        /// <summary>
        /// Parses the typed argument texts into a value array using each
        /// parameter's type. Optional params left empty use their default.
        /// Returns null and logs a warning when a required param cannot parse.
        /// </summary>
        public object[] ParseArgs()
        {
            if (Arguments.Length == 0)
                return ArgumentUtility.EmptyArgs;

            var values = new object[Arguments.Length];
            for (int i = 0; i < Arguments.Length; i++)
            {
                var pi = Arguments[i];
                Type pt = pi.ParameterType;
                if (pt.IsByRef) pt = pt.GetElementType();

                string text = i < ArgInputTexts.Count ? ArgInputTexts[i] : "";

                if (string.IsNullOrEmpty(text))
                {
                    if (pi.IsOptional)
                        values[i] = pi.DefaultValue;
                    else if (!pt.IsValueType)
                        values[i] = null; // reference types may be null
                    else
                        values[i] = Activator.CreateInstance(pt);
                    continue;
                }

                if (pt == typeof(string))
                {
                    values[i] = text;
                    continue;
                }

                if (ParseUtility.TryParse(text, pt, out object parsed, out Exception ex))
                {
                    values[i] = parsed;
                }
                else
                {
                    ExplorerCore.LogWarning($"Cannot parse argument '{pi.Name}' ({pt.Name}): {ex?.Message ?? "bad input"}");
                    return null;
                }
            }
            return values;
        }

        public virtual void SetInspectorOwner(ReflectionInspector inspector, MemberInfo member)
        {
            this.Owner = inspector;
            this.NameLabelText = this switch
            {
                CacheMethod => SignatureHighlighter.ParseMethod(member as MethodInfo),
                CacheConstructor => SignatureHighlighter.ParseConstructor(member as ConstructorInfo),
                _ => SignatureHighlighter.Parse(member.DeclaringType, false, member),
            };

            this.NameForFiltering = SignatureHighlighter.RemoveHighlighting(NameLabelText);
            this.NameLabelTextRaw = NameForFiltering;
        }

        public override void ReleasePooledObjects()
        {
            base.ReleasePooledObjects();
        }

        protected abstract object TryEvaluate();

        protected abstract void TrySetValue(object value);

        /// <summary>
        /// Evaluate is called when first shown (if ShouldAutoEvaluate), or else when Evaluate button is clicked, or auto-updated.
        /// </summary>
        public void Evaluate()
        {
            SetValueFromSource(TryEvaluate());
        }

        /// <summary>
        /// Called when user presses the Evaluate button.
        /// </summary>
        public void EvaluateAndSetCell()
        {
            Evaluate();
            if (CellView != null)
                SetDataToCell(CellView);
        }

        public override void TrySetUserValue(object value)
        {
            TrySetValue(value);
            Evaluate();
        }

        private static readonly Color evalEnabledColor = new(0.15f, 0.25f, 0.15f);
        private static readonly Color evalDisabledColor = new(0.15f, 0.15f, 0.15f);

        protected override bool TryAutoEvaluateIfUnitialized(CacheObjectCell objectcell)
        {
            CacheMemberCell cell = objectcell as CacheMemberCell;

            if (cell.EvaluateHolder != null)
                cell.EvaluateHolder.SetActive(false);

            // Methods and ctors (ShouldAutoEvaluate == false) show the row's
            // Evaluate button so the user can run them.
            if (cell.EvaluateButton != null)
                cell.EvaluateButton.GameObject.SetActive(!ShouldAutoEvaluate);

            if (State == ValueState.NotEvaluated && !ShouldAutoEvaluate)
            {
                SetValueState(cell, ValueStateArgs.Default);
                cell.RefreshSubcontentButton();

                return false;
            }

            if (State == ValueState.NotEvaluated)
                Evaluate();

            return true;
        }

        public void OnEvaluateClicked()
        {
            if (!HasArguments)
            {
                EvaluateAndSetCell();
            }
            else
            {
                // Open the argument editor so the user can fill the params,
                // then Run evaluates with them.
                if (CellView != null)
                    CellView.Occupant?.OnCellSubContentToggle();
                else
                    EvaluateAndSetCell();
            }
        }
    }
}
