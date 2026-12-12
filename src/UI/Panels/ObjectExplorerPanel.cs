using SaS2Explorer.ObjectExplorer;
using SaS2Explorer.UI;

namespace SaS2Explorer.UI.Panels
{
    /// <summary>
    /// Object explorer panel: search game entities, singletons, or classes
    /// and inspect them. Game-native port; there are no Unity scenes here.
    /// </summary>
    public class ObjectExplorerPanel : PanelBase
    {
        public static ObjectExplorerPanel Instance { get; private set; }

        private ObjectSearch search;

        public ObjectExplorerPanel() : base()
        {
            Instance = this;
        }

        public override void Construct()
        {
            search = new ObjectSearch(this);
            search.ConstructUI(ContentRoot);
        }

        public override void Update()
        {
            search?.Update();
        }
    }
}
