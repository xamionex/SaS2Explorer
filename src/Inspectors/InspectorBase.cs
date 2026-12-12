using SaS2Explorer.UI;
using SaS2Explorer.Utility;

namespace SaS2Explorer.Inspectors
{
    public abstract class InspectorBase : IPooledObject
    {
        public bool IsActive { get; internal set; }
        public object Target { get; set; }
        public Type TargetType { get; protected set; }

        public InspectorTab Tab { get; internal set; }

        public UIObject UIRoot { get; set; }

        public float DefaultHeight => -1f;
        public abstract UIObject CreateContent(UIObject parent);

        public abstract void Update();

        public abstract void CloseInspector();

        public virtual void OnBorrowedFromPool(object target)
        {
            this.Target = target;
            this.TargetType = target is Type type ? type : target.GetActualType();

            Tab = Pool.Borrow<InspectorTab>();
            if (Tab.UIRoot == null)
            {
                var navbar = SaS2Explorer.UI.Panels.InspectorPanel.Instance?.NavbarHolder;
                Tab.CreateContent(Tab.UIRoot = new UIObject("InspectorTab", navbar));
                // Position is assigned by InspectorPanel.RelayoutTabs (fired
                // via OnInspectedTabsChanged), so tabs always pack left.
                Tab.UIRoot.Rect = new UIRect(0, 0, 260, 25);
            }

            Tab.TabButton.OnClick += OnTabButtonClicked;
            Tab.CloseButton.OnClick += CloseInspector;
        }

        public virtual void OnReturnToPool()
        {
            Tab.TabButton.OnClick -= OnTabButtonClicked;
            Tab.CloseButton.OnClick -= CloseInspector;

            // Fully destroy the body tree. The inspector is pooled, so without
            // this, a reused inspector would keep (and re-share) the old body,
            // causing overlapping/switch bugs between inspectors.
            if (UIRoot != null)
            {
                UIRoot.Destroy();
                UIRoot = null;
            }

            // Destroy the tab widget so it leaves the navbar.
            Tab.UIRoot?.Destroy();
            Tab.UIRoot = null;

            // Clear the tab's widget refs (the pool does not call
            // OnReturnToPool itself) so the next borrow rebuilds the UI.
            Tab.OnReturnToPool();
            Pool.Return(Tab);

            this.Target = null;
        }

        public virtual void OnSetActive()
        {
            Tab.SetTabColor(true);
            UIRoot.SetActive(true);
            IsActive = true;
        }

        public virtual void OnSetInactive()
        {
            Tab.SetTabColor(false);
            UIRoot.SetActive(false);
            IsActive = false;
        }

        private void OnTabButtonClicked()
        {
            InspectorManager.SetInspectorActive(this);
        }
    }
}
