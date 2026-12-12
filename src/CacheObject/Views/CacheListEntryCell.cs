using SaS2Explorer.CacheObject.IValues;
using SaS2Explorer.UI;
using Color = Common.Color;

namespace SaS2Explorer.CacheObject.Views
{
    public class CacheListEntryCell : CacheObjectCell
    {
        public Image Image { get; private set; }
        public InteractiveList ListOwner => Occupant?.Owner as InteractiveList;

        public static Color EvenColor = new(0.12f, 0.12f, 0.12f);
        public static Color OddColor = new(0.1f, 0.1f, 0.1f);

        public override void BuildUI()
        {
            base.BuildUI();
            Image = UIRoot.AddComponent<Image>();
            Image.alpha = 0.3f;
            Image.boxIndex = 1;
        }

        public void SetBackground(int index)
        {
            if (Image == null) return;
            Image.color = index % 2 == 0 ? EvenColor : OddColor;
        }
    }
}
