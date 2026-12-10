
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ItemInventory playerInventory;
    [SerializeField] private Transform inventoryGrid;
    [SerializeField] private InventorySlotUI slotPrefab;
    [Header("Inventory Window")]
    [SerializeField] private GameObject inventoryPanel;

    private bool isOpen;


    private readonly List<InventorySlotUI> slotUIs =
        new List<InventorySlotUI>();

    private void Start()
    {
        if (playerInventory == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");

            if (player != null)
                playerInventory = player.GetComponent<ItemInventory>();
        }

        if (playerInventory == null)
        {
            Debug.LogError("InventoryUI: Could not find Player inventory.");
            return;
        }
        if (playerInventory == null)
        {
            GameObject player =
                GameObject.FindGameObjectWithTag("Player");

            if (player != null)
                playerInventory =
                    player.GetComponent<ItemInventory>();
        }

        if (playerInventory == null ||
            inventoryGrid == null ||
            slotPrefab == null)
        {
            Debug.LogError(
                "InventoryUI: Missing required references.",
                this
            );
            return;
        }

        // Remove any existing template slots in the grid.
        foreach (Transform child in inventoryGrid)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        // Create one UI slot for every inventory slot.
        for (int i = 0; i < playerInventory.Capacity; i++)
        {
            InventorySlotUI slot =
                Instantiate(slotPrefab, inventoryGrid);

            slot.gameObject.SetActive(true);
            slotUIs.Add(slot);
        }

        playerInventory.OnInventoryChanged += RefreshInventory;

        RefreshInventory();
        isOpen = false;
        inventoryPanel.SetActive(false);
    }

    private void RefreshInventory()
    {
        for (int i = 0; i < slotUIs.Count; i++)
        {
            slotUIs[i].Refresh(playerInventory.Slots[i]);
        }
    }

    private void OnDestroy()
    {
        if (playerInventory != null)
            playerInventory.OnInventoryChanged -= RefreshInventory;
    }


    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.tabKey.wasPressedThisFrame)
        {
            ToggleInventory();
        }
    }

    
    
    private void ToggleInventory()
    {
        isOpen = !isOpen;

        inventoryPanel.SetActive(isOpen);

        // Pause the game when inventory is open.
        Time.timeScale = isOpen ? 0f : 1f;

        // Disable gameplay inputs.
        if (GameInput.Controls != null)
        {
            if (isOpen)
                GameInput.Controls.Gameplay.Disable();
            else
                GameInput.Controls.Gameplay.Enable();
        }

        // Control the mouse cursor.
        Cursor.lockState = isOpen
            ? CursorLockMode.None
            : CursorLockMode.Locked;

        Cursor.visible = isOpen;
    }


    private void OnDisable()
    {
        if (!isOpen)
            return;

        isOpen = false;
        Time.timeScale = 1f;

        if (GameInput.Controls != null)
            GameInput.Controls.Gameplay.Enable();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }



}
