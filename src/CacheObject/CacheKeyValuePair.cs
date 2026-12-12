using SaS2Explorer.CacheObject.IValues;
using SaS2Explorer.CacheObject.Views;
using SaS2Explorer.Utility;

namespace SaS2Explorer.CacheObject
{
    public class CacheKeyValuePair : CacheObjectBase
    {
        public int DictIndex;
        public object DictKey;
        public object DisplayedKey;

        public bool KeyInputWanted;
        public bool InspectWanted;
        public string KeyLabelText;
        public string KeyInputText;
        public string KeyInputTypeText;

        public override bool ShouldAutoEvaluate => true;
        public override bool HasArguments => false;
        public override bool CanWrite => Owner.CanWrite;

        public void SetDictOwner(InteractiveDictionary dict, int index)
        {
            this.Owner = dict;
            this.DictIndex = index;
        }

        public void SetKey(object key)
        {
            this.DictKey = key;
            this.DisplayedKey = key;

            if (DisplayedKey == null)
            {
                KeyInputWanted = false;
                InspectWanted = false;
                KeyLabelText = "null";
                return;
            }

            Type type = DisplayedKey.GetType();
            if (ParseUtility.CanParse(type))
            {
                KeyInputWanted = true;
                KeyInputText = ParseUtility.ToStringForInput(DisplayedKey, type);
                KeyInputTypeText = SignatureHighlighter.Parse(type, false);
            }
            else
            {
                KeyInputWanted = false;
                InspectWanted = type != typeof(bool) && !type.IsEnum;
                KeyLabelText = ToStringUtility.ToStringWithType(DisplayedKey, type, true);
            }
        }

        public override void SetDataToCell(CacheObjectCell cell)
        {
            base.SetDataToCell(cell);

            CacheKeyValuePairCell kvpCell = cell as CacheKeyValuePairCell;

            kvpCell.NameLabel.text = $"{DictIndex}:";
            kvpCell.HiddenNameLabel.text = "";
            kvpCell.SetBackground(DictIndex);

            if (KeyInputWanted)
            {
                kvpCell.KeyLabel.gameObject.SetActive(false);
                kvpCell.KeyInspectButton.GameObject.SetActive(false);

                // Show the key text via the name label area (game-native: no inline input row)
                kvpCell.KeyLabel.text = KeyInputText;
                kvpCell.KeyLabel.gameObject.SetActive(true);
            }
            else
            {
                kvpCell.KeyLabel.gameObject.SetActive(true);
                kvpCell.KeyInspectButton.GameObject.SetActive(InspectWanted);

                kvpCell.KeyLabel.text = KeyLabelText;
            }
        }

        public override void TrySetUserValue(object value)
        {
            (Owner as InteractiveDictionary).TrySetValueToKey(DictKey, value, DictIndex);
        }

        protected override bool TryAutoEvaluateIfUnitialized(CacheObjectCell cell) => true;
    }
}
