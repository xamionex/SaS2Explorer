using System.Collections;
using SaS2Explorer.Utility;
using SaS2Explorer.CacheObject.Views;
using SaS2Explorer.UI;
using Color = Common.Color;

namespace SaS2Explorer.CacheObject.IValues
{
    public class InteractiveDictionary : InteractiveValue, ICellPoolDataSource<CacheKeyValuePairCell>, ICacheObjectController
    {
        CacheObjectBase ICacheObjectController.ParentCacheObject => this.CurrentOwner;
        object ICacheObjectController.Target => this.CurrentOwner.Value;
        public Type TargetType { get; private set; }

        public override bool CanWrite => base.CanWrite && RefIDictionary != null && !RefIDictionary.IsReadOnly;

        public Type KeysType;
        public Type ValuesType;
        public IDictionary RefIDictionary;

        public int ItemCount => cachedEntries.Count;

        public float GetItemHeight(int index) => 0f;

        private readonly List<CacheKeyValuePair> cachedEntries = new();

        public ScrollPool<CacheKeyValuePairCell> DictScrollPool { get; private set; }

        private Text NotSupportedLabel;

        public Text TopLabel;

        public override void OnBorrowed(CacheObjectBase owner)
        {
            base.OnBorrowed(owner);

            if (DictScrollPool != null)
                DictScrollPool.Refresh(true, true);
        }

        public override void ReleaseFromOwner()
        {
            base.ReleaseFromOwner();

            ClearAndRelease();
        }

        private void ClearAndRelease()
        {
            RefIDictionary = null;

            foreach (CacheKeyValuePair entry in cachedEntries)
            {
                entry.UnlinkFromView();
                entry.ReleasePooledObjects();
            }

            cachedEntries.Clear();
        }

        public override void SetValue(object value)
        {
            if (value == null)
            {
                // should never be null
                ClearAndRelease();
                return;
            }
            else
            {
                Type type = value.GetActualType();
                ReflectionUtility.TryGetEntryTypes(type, out KeysType, out ValuesType);

                CacheEntries(value);

                if (TopLabel != null)
                    TopLabel.text = $"[{cachedEntries.Count}] {SignatureHighlighter.Parse(type, false)}";
            }

            this.DictScrollPool?.Refresh(true, false);
        }

        private void CacheEntries(object value)
        {
            RefIDictionary = value as IDictionary;

            if (ReflectionUtility.TryGetDictEnumerator(value, out IEnumerator<DictionaryEntry> dictEnumerator))
            {
                if (NotSupportedLabel != null)
                    NotSupportedLabel.gameObject.SetActive(false);

                int idx = 0;
                while (dictEnumerator.MoveNext())
                {
                    CacheKeyValuePair cache;
                    if (idx >= cachedEntries.Count)
                    {
                        cache = new CacheKeyValuePair();
                        cache.SetDictOwner(this, idx);
                        cachedEntries.Add(cache);
                    }
                    else
                        cache = cachedEntries[idx];

                    cache.SetFallbackType(ValuesType);
                    cache.SetKey(dictEnumerator.Current.Key);
                    cache.SetValueFromSource(dictEnumerator.Current.Value);

                    idx++;
                }

                // Remove excess cached entries if dict count decreased
                if (cachedEntries.Count > idx)
                {
                    for (int i = cachedEntries.Count - 1; i >= idx; i--)
                    {
                        CacheKeyValuePair cache = cachedEntries[i];
                        if (cache.CellView != null)
                            cache.UnlinkFromView();

                        cache.ReleasePooledObjects();
                        cachedEntries.RemoveAt(i);
                    }
                }
            }
            else
            {
                if (NotSupportedLabel != null)
                    NotSupportedLabel.gameObject.SetActive(true);
            }
        }

        // Setting value to dictionary

        public void TrySetValueToKey(object key, object value, int keyIndex)
        {
            try
            {
                if (!RefIDictionary.Contains(key))
                {
                    ExplorerCore.LogWarning("Unable to set key! Key may have been boxed.");
                    return;
                }

                RefIDictionary[key] = value;

                CacheKeyValuePair entry = cachedEntries[keyIndex];
                entry.SetValueFromSource(value);
                if (entry.CellView != null)
                    entry.SetDataToCell(entry.CellView);
            }
            catch (Exception ex)
            {
                ExplorerCore.LogWarning($"Exception setting IDictionary key! {ex}");
            }
        }

        // KVP entry scroll pool

        public void OnCellBorrowed(CacheKeyValuePairCell cell) { }

        public void SetCell(CacheKeyValuePairCell cell, int index)
        {
            CacheObjectControllerHelper.SetCell(cell, index, cachedEntries, null);
        }

        public override UIObject CreateContent(UIObject parent)
        {
            UIRoot = new UIObject("InteractiveDict", parent);
            UIRoot.Rect = new UIRect(0, 0, 1400, 480);

            // Entries label
            TopLabel = UIFactory.CreateLabel(UIRoot, "EntryLabel", "not set", TextAnchor.MiddleLeft);
            TopLabel.gameObject.Rect = new UIRect(4, 2, 1392, 28);
            TopLabel.fontSize = 16;

            // key / value titles
            var keyTitle = UIFactory.CreateLabel(UIRoot, "KeyTitle", "Keys", TextAnchor.MiddleLeft);
            keyTitle.gameObject.Rect = new UIRect(20, 32, 500, 22);

            var valueTitle = UIFactory.CreateLabel(UIRoot, "ValueTitle", "Values", TextAnchor.MiddleLeft);
            valueTitle.gameObject.Rect = new UIRect(560, 32, 800, 22);

            // entry scroll pool
            DictScrollPool = UIFactory.CreateScrollPool<CacheKeyValuePairCell>(UIRoot, "EntryList",
                out var contentObj, out _);
            DictScrollPool.Viewport.Rect = new UIRect(4, 58, 1392, 416);
            DictScrollPool.Content.Rect = new UIRect(0, 0, 1392, 416);
            DictScrollPool.CellHeight = 30f;
            DictScrollPool.Initialize();
            DictScrollPool.SetDataSource(this);

            NotSupportedLabel = UIFactory.CreateLabel(contentObj, "NotSupportedMessage",
                "The IDictionary failed to enumerate.",
                TextAnchor.MiddleLeft, Color.Red);
            NotSupportedLabel.gameObject.Rect = new UIRect(0, 0, 1200, 25);
            NotSupportedLabel.gameObject.SetActive(false);

            return UIRoot;
        }
    }
}
