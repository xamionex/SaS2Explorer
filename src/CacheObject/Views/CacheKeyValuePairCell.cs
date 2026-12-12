using SaS2Explorer.CacheObject.IValues;
using SaS2Explorer.Inspectors;
using SaS2Explorer.UI;
using Color = Common.Color;

namespace SaS2Explorer.CacheObject.Views
{
    public class CacheKeyValuePairCell : CacheObjectCell
    {
        public Image Image { get; private set; }
        public InteractiveDictionary DictOwner => Occupant?.Owner as InteractiveDictionary;

        public Text KeyLabel;
        public ButtonRef KeyInspectButton;

        public static Color EvenColor = new(0.07f, 0.07f, 0.07f);
        public static Color OddColor = new(0.063f, 0.063f, 0.063f);

        public int AdjustedWidth => UIRoot != null ? UIRoot.Rect.Width - 70 : 1000;

        private void KeyInspectClicked()
        {
            if (Occupant is CacheKeyValuePair kvp)
                InspectorManager.Inspect(kvp.DictKey, this.Occupant);
        }

        public override void BuildUI()
        {
            base.BuildUI();
            Image = UIRoot.AddComponent<Image>();
            Image.alpha = 0.3f;
            Image.boxIndex = 1;

            // Key area: inspect button + key label
            KeyInspectButton = UIFactory.CreateButton(UIRoot, "KeyInspectButton", "Inspect",
                new Color(0.15f, 0.15f, 0.15f));
            KeyInspectButton.GameObject.Rect = new UIRect(40, 3, 60, 24);
            KeyInspectButton.OnClick += KeyInspectClicked;

            KeyLabel = UIFactory.CreateLabel(UIRoot, "KeyLabel", "<i>empty</i>", TextAnchor.MiddleLeft);
            KeyLabel.gameObject.Rect = new UIRect(110, 2, 420, 26);
        }

        public void SetBackground(int index)
        {
            if (Image == null) return;
            Image.color = index % 2 == 0 ? EvenColor : OddColor;
        }
    }
}
