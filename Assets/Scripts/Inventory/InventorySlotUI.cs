
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventorySlotUI : MonoBehaviour
{
    [SerializeField] private Image itemIcon;
    [SerializeField] private TMP_Text quantityText;

    public void Refresh(InventorySlot slot)
    {
        bool hasItem = slot != null && !slot.IsEmpty;

        // Hide everything when the slot is empty.
        if (!hasItem)
        {
            itemIcon.gameObject.SetActive(false);
            quantityText.text = "";
            return;
        }

        Sprite icon = slot.Item.Icon;

        // Show icon only if one is assigned.
        itemIcon.sprite = icon;
        itemIcon.gameObject.SetActive(icon != null);

        // Show the real item quantity.
        quantityText.text = slot.Quantity > 1
            ? slot.Quantity.ToString()
            : "";
    }
}
