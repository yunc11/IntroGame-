
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class HotbarUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ItemInventory playerInventory;
    [SerializeField] private PlayerEquipment playerEquipment;
    [SerializeField] private InventorySlotUI slotPrefab;

    [Header("Appearance")]
    [SerializeField] private Color normalColor =
        new Color32(52, 65, 85, 255);

    [SerializeField] private Color selectedColor =
        new Color32(85, 112, 150, 255);

    private readonly List<InventorySlotUI> slots =
        new List<InventorySlotUI>();

    private int selectedSlot = 0;

    private void Start()
    {
        if (playerInventory == null)
        {
            GameObject player =
                GameObject.FindGameObjectWithTag("Player");

            if (player != null)
                playerInventory =
                    player.GetComponent<ItemInventory>();
        }

        if (playerInventory == null || slotPrefab == null)
        {
            Debug.LogError("HotbarUI: Missing references.");
            return;
        }
        if (playerEquipment == null)
        {
            playerEquipment =
                playerInventory.GetComponent<PlayerEquipment>();
        }
        int count = Mathf.Min(5, playerInventory.Capacity);

        for (int i = 0; i < count; i++)
        {
            InventorySlotUI slot =
                Instantiate(slotPrefab, transform);

            slot.gameObject.SetActive(true);

            RectTransform rect =
                slot.GetComponent<RectTransform>();

            rect.sizeDelta = new Vector2(58f, 60f);

            slots.Add(slot);
        }

        playerInventory.OnInventoryChanged += Refresh;
        Refresh();
    }

    private void Update()
    {
        if (Keyboard.current == null || slots.Count == 0)
            return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame)
            SelectSlot(0);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame)
            SelectSlot(1);
        else if (Keyboard.current.digit3Key.wasPressedThisFrame)
            SelectSlot(2);
        else if (Keyboard.current.digit4Key.wasPressedThisFrame)
            SelectSlot(3);
        else if (Keyboard.current.digit5Key.wasPressedThisFrame)
            SelectSlot(4);
    }

    private void SelectSlot(int index)
    {
        if (index < 0 || index >= slots.Count)
            return;

        selectedSlot = index;

        if (playerEquipment != null)
            playerEquipment.SelectSlot(index);

        Refresh();
    }

    private void Refresh()
    {
        if (playerInventory == null)
            return;

        for (int i = 0; i < slots.Count; i++)
        {
            slots[i].Refresh(playerInventory.Slots[i]);

            Image background = slots[i].GetComponent<Image>();

            if (background != null)
            {
                background.color =
                    i == selectedSlot
                        ? selectedColor
                        : normalColor;
            }
        }
    }

    private void OnDestroy()
    {
        if (playerInventory != null)
            playerInventory.OnInventoryChanged -= Refresh;
    }
}
