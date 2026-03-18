using UnityEngine;
using UnityEngine.InputSystem;

// ─────────────────────────────────────────────────────────────────────────────
// InputManager  (singleton)
//
// Manages all input actions for the game.
// All actions live in the assigned PlayerInput component's action map.
//
// Other scripts subscribe / unsubscribe in Start() / OnDestroy():
//
//   InputManager.Instance.Select.performed += OnSelect;
//   InputManager.Instance.Select.performed -= OnSelect;
//
// ─────────────────────────────────────────────────────────────────────────────
public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }

    [SerializeField] private PlayerInput playerInput;

    // ── Exposed actions ───────────────────────────────────────────────────────
    public InputAction PanCamera     { get; private set; }  // left mouse
    public InputAction Select        { get; private set; }  // right mouse
    public InputAction ChangeTarget  { get; private set; }  // middle mouse
    public InputAction Zoom          { get; private set; }  // scroll wheel
    public InputAction PlaceConfirm  { get; private set; }  // left mouse (placement)
    public InputAction Cancel        { get; private set; }  // ESC / right click
    public InputAction ToggleDebug   { get; private set; }  // Space


    private void Awake()
    {
        // Singleton pattern with scene persistence
        if (Instance != null) 
        { 
            Destroy(gameObject); 
            return; 
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Validate PlayerInput reference
        if (playerInput == null)
        {
            Debug.LogError("[InputManager] PlayerInput component not assigned in Inspector!");
            return;
        }

        // Find all actions from the PlayerInput's action asset
        PanCamera =    playerInput.actions.FindAction("PanCamera");
        Select =       playerInput.actions.FindAction("Select");
        ChangeTarget = playerInput.actions.FindAction("ChangeTarget");
        Zoom =         playerInput.actions.FindAction("Zoom");
        PlaceConfirm = playerInput.actions.FindAction("PlaceConfirm");
        Cancel =       playerInput.actions.FindAction("Cancel");
        ToggleDebug =  playerInput.actions.FindAction("ToggleDebug");

        // Validate that all actions were found
        ValidateActions();

        // CRITICAL: Enable the input actions so they can receive input
        playerInput.actions.Enable();

        Debug.Log("[InputManager] Input system initialized and enabled");
    }

    private void OnDestroy()
    {
        // Clean up: disable actions when destroyed
        if (playerInput != null && playerInput.actions != null)
        {
            playerInput.actions.Disable();
        }
        
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Validation
    // ─────────────────────────────────────────────────────────────────────────

    private void ValidateActions()
    {
        if (PanCamera == null)    Debug.LogError("[InputManager] PanCamera action not found!");
        if (Select == null)       Debug.LogError("[InputManager] Select action not found!");
        if (ChangeTarget == null) Debug.LogError("[InputManager] ChangeTarget action not found!");
        if (Zoom == null)         Debug.LogError("[InputManager] Zoom action not found!");
        if (PlaceConfirm == null) Debug.LogError("[InputManager] PlaceConfirm action not found!");
        if (Cancel == null)       Debug.LogError("[InputManager] Cancel action not found!");
        if (ToggleDebug == null)  Debug.LogError("[InputManager] ToggleDebug action not found!");
    }

#if UNITY_EDITOR
    // ─────────────────────────────────────────────────────────────────────────
    // Editor-only debugging
    // ─────────────────────────────────────────────────────────────────────────

    [ContextMenu("Debug: Print Action States")]
    private void DebugPrintActionStates()
    {
        if (playerInput == null || playerInput.actions == null)
        {
            Debug.Log("[InputManager] PlayerInput or actions are null");
            return;
        }

        Debug.Log($"[InputManager] Actions enabled: {playerInput.actions.enabled}");
        Debug.Log($"[InputManager] PanCamera enabled: {PanCamera?.enabled ?? false}");
        Debug.Log($"[InputManager] Select enabled: {Select?.enabled ?? false}");
        Debug.Log($"[InputManager] ChangeTarget enabled: {ChangeTarget?.enabled ?? false}");
        Debug.Log($"[InputManager] Zoom enabled: {Zoom?.enabled ?? false}");
        Debug.Log($"[InputManager] PlaceConfirm enabled: {PlaceConfirm?.enabled ?? false}");
        Debug.Log($"[InputManager] Cancel enabled: {Cancel?.enabled ?? false}");
        Debug.Log($"[InputManager] ToggleDebug enabled: {ToggleDebug?.enabled ?? false}");
    }
#endif
}