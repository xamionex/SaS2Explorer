using SaS2Explorer.CacheObject;
using SaS2Explorer.Inspectors;
using SaS2Explorer.Utility;
using SaS2Explorer.UI;
using SaS2Explorer.UI.Panels;

namespace SaS2Explorer
{
    public static class InspectorManager
    {
        public static readonly List<InspectorBase> Inspectors = new();

        public static InspectorBase ActiveInspector { get; private set; }
        private static InspectorBase lastActiveInspector;

        public static float PanelWidth = 1400f;

        public static event Action OnInspectedTabsChanged;

        public static void Inspect(object obj, CacheObjectBase parent = null)
        {
            if (obj.IsNullOrDestroyed())
                return;

            if (TryFocusActiveInspector(obj))
                return;

            CreateInspector<ReflectionInspector>(obj, false, parent);
        }

        public static void Inspect(Type type)
        {
            if (TryFocusActiveInspector(type))
                return;

            CreateInspector<ReflectionInspector>(type, true);
        }

        static bool TryFocusActiveInspector(object target)
        {
            foreach (InspectorBase inspector in Inspectors)
            {
                bool shouldFocus = false;

                if (target is Type targetAsType)
                {
                    if (inspector.TargetType?.FullName == targetAsType.FullName)
                        shouldFocus = true;
                }
                else if (inspector.Target.ReferenceEqual(target))
                {
                    shouldFocus = true;
                }

                if (shouldFocus)
                {
                    UIManager.SetExplorerActive(true);
                    UIManager.SelectTab(2); // Inspector panel index
                    SetInspectorActive(inspector);
                    return true;
                }
            }
            return false;
        }

        public static void SetInspectorActive(InspectorBase inspector)
        {
            UnsetActiveInspector();

            ActiveInspector = inspector;
            inspector.OnSetActive();
        }

        public static void UnsetActiveInspector()
        {
            if (ActiveInspector != null)
            {
                lastActiveInspector = ActiveInspector;
                ActiveInspector.OnSetInactive();
                ActiveInspector = null;
            }
        }

        public static void CloseAllTabs()
        {
            if (Inspectors.Any())
            {
                for (int i = Inspectors.Count - 1; i >= 0; i--)
                    Inspectors[i].CloseInspector();

                Inspectors.Clear();
            }
        }

        static void CreateInspector<T>(object target, bool staticReflection = false, CacheObjectBase parent = null) where T : InspectorBase, new()
        {
            T inspector = Pool.Borrow<T>();
            Inspectors.Add(inspector);
            inspector.Target = target;

            if (parent != null && parent.CanWrite)
            {
                // only set parent cache object if we are inspecting a struct, otherwise there is no point.
                if (target.GetType().IsValueType && inspector is ReflectionInspector ri)
                    ri.ParentCacheObject = parent;
            }

            UIManager.SetExplorerActive(true);
            UIManager.SelectTab(2); // Inspector panel index

            var panel = UIManager.GetPanel<InspectorPanel>();
            if (panel != null)
            {
                if (inspector.UIRoot == null)
                    inspector.CreateContent(inspector.UIRoot = new UIObject("Inspector_" + Inspectors.Count, panel.ContentRoot));
                inspector.UIRoot.parent = panel.ContentRoot;
                inspector.UIRoot.Rect = new UIRect(10, 40, 1880, 1000);
            }

            if (inspector is ReflectionInspector reflectInspector)
                reflectInspector.StaticOnly = staticReflection;

            inspector.OnBorrowedFromPool(target);
            SetInspectorActive(inspector);

            OnInspectedTabsChanged?.Invoke();
        }

        public static void ReleaseInspector<T>(T inspector) where T : InspectorBase, new()
        {
            if (lastActiveInspector == inspector)
                lastActiveInspector = null;

            bool wasActive = ActiveInspector == inspector;
            int wasIdx = Inspectors.IndexOf(inspector);

            Inspectors.Remove(inspector);
            inspector.OnReturnToPool();
            Pool.Return(inspector);

            if (wasActive)
            {
                ActiveInspector = null;
                // Try focus another inspector, or close the window.
                if (lastActiveInspector != null)
                {
                    SetInspectorActive(lastActiveInspector);
                    lastActiveInspector = null;
                }
                else if (Inspectors.Any())
                {
                    int newIdx = Math.Min(Inspectors.Count - 1, Math.Max(0, wasIdx - 1));
                    SetInspectorActive(Inspectors[newIdx]);
                }
            }

            OnInspectedTabsChanged?.Invoke();
        }

        internal static void Update()
        {
            for (int i = Inspectors.Count - 1; i >= 0; i--)
                Inspectors[i].Update();
        }
    }
}
