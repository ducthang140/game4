using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>One product card in the store (prefab Assets/_Game/UI/Prefabs/StoreRow).</summary>
    public class StoreRow : MonoBehaviour
    {
        public TMP_Text Title, Desc, Tag, Price;
        public RectTransform Chips;
        public Button Buy;
        [System.NonSerialized] public ShopCatalog.Product Product;
    }
}
