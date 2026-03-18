using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ═════════════════════════════════════════════════════════════════════════════
// TowerUIButton - Individual tower button in the UI
//
// REQUIRED COMPONENTS:
// - Button component
// - Image component (for tower icon)
//
// OPTIONAL CHILDREN:
// - Cooldown overlay (Image with fill)
// - Cost text (TextMeshProUGUI)
// - Cooldown text (TextMeshProUGUI)
// ═════════════════════════════════════════════════════════════════════════════

[RequireComponent(typeof(Button), typeof(Image))]
public class TowerUIButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("References")]
    [SerializeField] private Image m_icon;
    [SerializeField] private Image m_cooldownOverlay;
    [SerializeField] private TextMeshProUGUI m_costText;
    [SerializeField] private TextMeshProUGUI m_cooldownText;
    
    [Header("Visual Feedback")]
    [SerializeField] private Color m_availableColor = Color.white;
    [SerializeField] private Color m_unavailableColor = new Color(0.5f, 0.5f, 0.5f, 1f);
    [SerializeField] private Color m_hoverColor = new Color(1f, 1f, 0.8f, 1f);
    
    private TowerConfigSO _towerConfig;
    private Button _button;
    private Image _buttonImage;
    private bool _isAvailable;
    private bool _isHovered;
    
    private void Awake()
    {
        _button = GetComponent<Button>();
        _buttonImage = GetComponent<Image>();
        
        if (m_icon == null) m_icon = _buttonImage;
        
        _button.onClick.AddListener(OnClick);
    }
    
    /// <summary>
    /// Initialize this button with a tower config
    /// </summary>
    public void Initialize(TowerConfigSO config)
    {
        _towerConfig = config;
        
        // Set icon
        if (m_icon != null && config.UISprite != null)
        {
            m_icon.sprite = config.UISprite;
        }
        
        // Set cost text
        if (m_costText != null)
        {
            m_costText.text = config.BuildCost > 0 
                ? $"${config.BuildCost}" 
                : "FREE";
        }
        
        UpdateVisuals();
    }
    
    private void Update()
    {
        if (_towerConfig == null || TowerInventory.Instance == null) return;
        
        // Update cooldown
        float cooldown = TowerInventory.Instance.GetCooldown(_towerConfig);
        
        if (m_cooldownOverlay != null)
        {
            bool onCooldown = cooldown > 0f;
            m_cooldownOverlay.gameObject.SetActive(onCooldown);
            
            if (onCooldown && _towerConfig.PlacementCooldown > 0f)
            {
                float fillAmount = cooldown / _towerConfig.PlacementCooldown;
                m_cooldownOverlay.fillAmount = fillAmount;
            }
        }
        
        if (m_cooldownText != null)
        {
            if (cooldown > 0f)
            {
                m_cooldownText.gameObject.SetActive(true);
                m_cooldownText.text = $"{cooldown:F1}s";
            }
            else
            {
                m_cooldownText.gameObject.SetActive(false);
            }
        }
        
        // Update availability
        bool available = TowerInventory.Instance.CanPlaceTower(_towerConfig);
        if (available != _isAvailable)
        {
            _isAvailable = available;
            UpdateVisuals();
        }
    }
    
    private void UpdateVisuals()
    {
        _button.interactable = _isAvailable;
        
        Color targetColor = _isAvailable ? m_availableColor : m_unavailableColor;
        if (_isHovered && _isAvailable)
            targetColor = m_hoverColor;
        
        _buttonImage.color = targetColor;
    }
    
    private void OnClick()
    {
        if (_towerConfig == null) return;
        if (TowerPlacementManager.Instance == null) return;
        
        // Start tower placement
        TowerPlacementManager.Instance.StartPlacement(_towerConfig);
        
        // Show details
        if (TowerUIManager.Instance != null)
        {
            TowerUIManager.Instance.ShowTowerDetails(_towerConfig);
        }
    }
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovered = true;
        UpdateVisuals();
        
        // Show hover details
        if (TowerUIManager.Instance != null && _towerConfig != null)
        {
            TowerUIManager.Instance.ShowTowerDetails(_towerConfig);
        }
    }
    
    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
        UpdateVisuals();
        
        // Hide details if not placing
        if (TowerUIManager.Instance != null && TowerPlacementManager.Instance != null)
        {
            if (!TowerPlacementManager.Instance.IsPlacing)
            {
                TowerUIManager.Instance.HideTowerDetails();
            }
        }
    }
    
    public TowerConfigSO GetTowerConfig()
    {
        return _towerConfig;
    }
}
