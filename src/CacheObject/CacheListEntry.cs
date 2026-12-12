using SaS2Explorer.Utility;
using SaS2Explorer.CacheObject.IValues;
using SaS2Explorer.CacheObject.Views;

namespace SaS2Explorer.CacheObject
{
    public class CacheListEntry : CacheObjectBase
    {
        public int ListIndex;

        public override bool ShouldAutoEvaluate => true;
        public override bool HasArguments => false;
        public override bool CanWrite => Owner?.CanWrite ?? false;

        public void SetListOwner(InteractiveList list, int listIndex)
        {
            this.Owner = list;
            this.ListIndex = listIndex;
        }

        public override void SetDataToCell(CacheObjectCell cell)
        {
            base.SetDataToCell(cell);

            CacheListEntryCell listCell = cell as CacheListEntryCell;

            listCell.NameLabel.text = $"{ListIndex}:";
            listCell.HiddenNameLabel.text = "";
            listCell.SetBackground(ListIndex);
        }

        public override void TrySetUserValue(object value)
        {
            (Owner as InteractiveList).TrySetValueToIndex(value, this.ListIndex);
        }

        protected override bool TryAutoEvaluateIfUnitialized(CacheObjectCell cell) => true;
    }
}
