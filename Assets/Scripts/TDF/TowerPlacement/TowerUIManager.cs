using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ═════════════════════════════════════════════════════════════════════════════
// TowerUIManager - Main UI controller for tower selection
//
// SETUP:
// - Create a Canvas with tower button slots
// - Assign button prefab and container
// - Assign detail panel references
// - Buttons are auto-generated from TowerInventory
// ═════════════════════════════════════════════════════════════════════════════

public class TowerUIManager : MonoBehaviour
{
    public static TowerUIManager Instance { get; private set; }
    
    [Header("Tower Selection")]
    [Tooltip("Prefab for tower buttons (must have TowerUIButton component)")]
    [SerializeField] private GameObject m_towerButtonPrefab;
    
    [Tooltip("Container where tower buttons are spawned (e.g., HorizontalLayoutGroup)")]
    [SerializeField] private Transform m_towerButtonContainer;
    
    [Header("Detail Panel")]
    [SerializeField] private GameObject m_detailPanel;
    [SerializeField] private Image m_detailIcon,m_placementIcon;
    [SerializeField] private TextMeshProUGUI m_detailName;
    [SerializeField] private TextMeshProUGUI m_detailType;
    [SerializeField] private TextMeshProUGUI m_detailCost;
    [SerializeField] private TextMeshProUGUI m_detailCooldown;
    [SerializeField] private TextMeshProUGUI m_detailRange;
    [SerializeField] private TextMeshProUGUI m_detailDamage;
    [SerializeField] private TextMeshProUGUI m_detailInterval;
    [SerializeField] private TextMeshProUGUI m_detailAOE;
    [SerializeField] private TextMeshProUGUI m_detailDescription;

    [SerializeField]
    private Slider m_detailSliderCooldown, m_detailSliderRange, m_detailSliderDamage, m_detailSliderInterval;
    
    [Header("Money Display")]
    [SerializeField] private TextMeshProUGUI m_moneyText;

    [Header("References")]
    [SerializeField] private Sprite m_spritePlacementAll;
    [SerializeField] Sprite m_spritePlacementGrass, m_spritePlacementSand;
    
    private List<TowerUIButton> _towerButtons = new();
    
    // ─────────────────────────────────────────────────────────────────────────
    
    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }
    
    private void Start()
    {
        // Hide detail panel initially
        if (m_detailPanel != null)
            m_detailPanel.SetActive(false);
        
        // Generate tower buttons
        GenerateTowerButtons();
        
        // Subscribe to inventory events
        if (TowerInventory.Instance != null)
        {
            TowerInventory.Instance.OnTowerAvailableChanged += OnTowerAvailabilityChanged;
            TowerInventory.Instance.OnMoneyChanged += OnMoneyChanged;
            
            // Initial money display
            OnMoneyChanged(TowerInventory.Instance.GetMoney());
        }
    }
    
    private void OnDestroy()
    {
        if (TowerInventory.Instance != null)
        {
            TowerInventory.Instance.OnTowerAvailableChanged -= OnTowerAvailabilityChanged;
            TowerInventory.Instance.OnMoneyChanged -= OnMoneyChanged;
        }
        
        if (Instance == this)
            Instance = null;
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Tower Button Generation
    // ─────────────────────────────────────────────────────────────────────────
    
    private void GenerateTowerButtons()
    {
        if (TowerInventory.Instance == null)
        {
            Debug.LogWarning("[TowerUI] TowerInventory not found!");
            return;
        }
        
        if (m_towerButtonPrefab == null || m_towerButtonContainer == null)
        {
            Debug.LogError("[TowerUI] Button prefab or container not assigned!");
            return;
        }
        
        // Clear existing buttons
        foreach (var btn in _towerButtons)
        {
            if (btn != null) Destroy(btn.gameObject);
        }
        _towerButtons.Clear();
        
        // Create button for each tower
        var towers = TowerInventory.Instance.GetAvailableTowers();
        foreach (var tower in towers)
        {
            if (tower == null) continue;
            
            GameObject btnObj = Instantiate(m_towerButtonPrefab, m_towerButtonContainer);
            TowerUIButton btn = btnObj.GetComponent<TowerUIButton>();
            
            if (btn != null)
            {
                btn.Initialize(tower);
                _towerButtons.Add(btn);
            }
            else
            {
                Debug.LogError("[TowerUI] Button prefab missing TowerUIButton component!");
                Destroy(btnObj);
            }
        }
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Detail Panel
    // ─────────────────────────────────────────────────────────────────────────
    
    public void ShowTowerDetails(TowerConfigSO tower)
    {
        if (m_detailPanel == null) return;
        if (tower == null) return;
        
        m_detailPanel.SetActive(true);
        
        // Icon
        if (m_detailIcon != null && tower.UISprite != null)
        {
            m_detailIcon.sprite = tower.UISprite;
            m_detailIcon.enabled = true;
        }
        
        // Basic info
        SetText(m_detailName, tower.TowerName);
        SetText(m_detailType, GetPlacementTypeString(tower.PlacementType));
        SetText(m_detailCost, tower.BuildCost > 0 ? $"Cost: {tower.BuildCost}" : "Cost: FREE");
        SetText(m_detailCooldown, $"Cooldown: {tower.PlacementCooldown:F1}s");
        
        // Combat stats
        SetText(m_detailRange, $"Range: {tower.AttackRange:F1}");
        SetText(m_detailDamage, $"Damage: {tower.Damage}");
        SetText(m_detailInterval, $"Attack Speed: {1/tower.AttackInterval:F2}s");
        
        m_detailSliderRange.value=tower.AttackRange;
        m_detailSliderDamage.value = tower.Damage;
        m_detailSliderInterval.value = 1/tower.AttackInterval;

        m_detailSliderCooldown.value = tower.PlacementCooldown;
        // AOE
        if (tower.AOERadius > 0f)
        {
            SetText(m_detailAOE, $"AOE Radius: {tower.AOERadius:F1}");
        }
        else
        {
            SetText(m_detailAOE, "AOE: Single Target");
        }
        
        // Description
        SetText(m_detailDescription, tower.Description);
    }
    
    public void HideTowerDetails()
    {
        if (m_detailPanel != null)
            m_detailPanel.SetActive(false);
    }
    
    private void SetText(TextMeshProUGUI textField, string value)
    {
        if (textField != null)
            textField.text = value;
    }
    
    private string GetPlacementTypeString(PlacementType type)
    {
        //ขอยาดแทรก logic ขี้เกียจเขียนแยก
        switch (type)
        {
            case PlacementType.Grass:
                m_placementIcon.sprite = m_spritePlacementGrass;
                return "Grass";
            case PlacementType.Sand:
                m_placementIcon.sprite = m_spritePlacementSand;
                return "Sand";
            case PlacementType.All:
                m_placementIcon.sprite = m_spritePlacementAll;
                return "Grass/Sand";
            default: return "???";
        }
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Event Handlers
    // ─────────────────────────────────────────────────────────────────────────
    
    private void OnTowerAvailabilityChanged(TowerConfigSO tower)
    {
        // Buttons update themselves in their Update() method
        // This is just here for future expansion
    }
    
    private void OnMoneyChanged(int newMoney)
    {
        if (m_moneyText != null)
        {
            m_moneyText.text = $"{newMoney}";
        }
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────
    
    /// <summary>
    /// Refresh all tower buttons (call after adding/removing towers from inventory)
    /// </summary>
    public void RefreshButtons()
    {
        GenerateTowerButtons();
    }
}
