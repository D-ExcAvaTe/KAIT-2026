using System;
using System.Collections.Generic;
using UnityEngine;

// ═════════════════════════════════════════════════════════════════════════════
// TowerInventory - Manages available towers and placement cooldowns
//
// USAGE:
// - Add this component to a GameObject in your scene
// - Assign tower configs in the inspector
// - UI reads from this to display available towers
// - Handles per-tower-type cooldowns (Plant vs Zombies style)
// ═════════════════════════════════════════════════════════════════════════════

public class TowerInventory : MonoBehaviour
{
    public static TowerInventory Instance { get; private set; }
    
    [Header("Available Towers")]
    [Tooltip("All tower types the player can place. Order determines UI display order.")]
    [SerializeField] private List<TowerConfigSO> m_availableTowers = new();
    
    [Header("Debug")]
    [SerializeField] private bool m_ignoreCooldowns = false;
    [SerializeField] private bool m_ignoreCosts = false;
    
    // Cooldown tracking per tower type
    private Dictionary<int, float> _towerCooldowns = new();
    
    // Events for UI
    public event Action<TowerConfigSO> OnTowerAvailableChanged;
    public event Action<int> OnMoneyChanged;
    
    // Current money (will be integrated later)
    private int _currentMoney = 999999; // TODO: Replace with real economy system
    
    // ─────────────────────────────────────────────────────────────────────────
    
    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        
        // Initialize cooldown tracking
        foreach (var tower in m_availableTowers)
        {
            if (tower != null)
                _towerCooldowns[tower.TowerTypeId] = 0f;
        }
    }
    
    private void Update()
    {
        // Tick down cooldowns
        if (!m_ignoreCooldowns)
        {
            bool anyChanged = false;
            var keys = new List<int>(_towerCooldowns.Keys);
            
            foreach (int towerTypeId in keys)
            {
                if (_towerCooldowns[towerTypeId] > 0f)
                {
                    float oldCooldown = _towerCooldowns[towerTypeId];
                    _towerCooldowns[towerTypeId] -= Time.deltaTime;
                    
                    // Notify UI when cooldown finishes
                    if (oldCooldown > 0f && _towerCooldowns[towerTypeId] <= 0f)
                    {
                        _towerCooldowns[towerTypeId] = 0f;
                        var tower = GetTowerConfig(towerTypeId);
                        if (tower != null)
                        {
                            anyChanged = true;
                            OnTowerAvailableChanged?.Invoke(tower);
                        }
                    }
                }
            }
        }
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────
    
    /// <summary>
    /// Get all available towers (for UI display)
    /// </summary>
    public List<TowerConfigSO> GetAvailableTowers()
    {
        return new List<TowerConfigSO>(m_availableTowers);
    }
    
    /// <summary>
    /// Check if a tower type can be placed right now
    /// </summary>
    public bool CanPlaceTower(TowerConfigSO tower)
    {
        if (tower == null) return false;
        
        // Check cooldown
        if (!m_ignoreCooldowns)
        {
            if (_towerCooldowns.TryGetValue(tower.TowerTypeId, out float cooldown))
            {
                if (cooldown > 0f) return false;
            }
        }
        
        // Check cost (prepared for future economy system)
        if (!m_ignoreCosts)
        {
            if (_currentMoney < tower.BuildCost)
                return false;
        }
        
        return true;
    }
    
    /// <summary>
    /// Get remaining cooldown for a tower type (0 = ready)
    /// </summary>
    public float GetCooldown(TowerConfigSO tower)
    {
        if (tower == null) return 0f;
        if (m_ignoreCooldowns) return 0f;
        
        if (_towerCooldowns.TryGetValue(tower.TowerTypeId, out float cooldown))
            return Mathf.Max(0f, cooldown);
        
        return 0f;
    }
    
    /// <summary>
    /// Called by TowerPlacementManager when a tower is successfully placed
    /// </summary>
    public void OnTowerPlaced(TowerConfigSO tower)
    {
        if (tower == null) return;
        
        // Start cooldown
        if (!m_ignoreCooldowns && tower.PlacementCooldown > 0f)
        {
            _towerCooldowns[tower.TowerTypeId] = tower.PlacementCooldown;
            OnTowerAvailableChanged?.Invoke(tower);
        }
        
        // Deduct cost (prepared for future)
        if (!m_ignoreCosts)
        {
            _currentMoney -= tower.BuildCost;
            OnMoneyChanged?.Invoke(_currentMoney);
        }
    }
    
    /// <summary>
    /// Add money (for future economy system)
    /// </summary>
    public void AddMoney(int amount)
    {
        _currentMoney += amount;
        OnMoneyChanged?.Invoke(_currentMoney);
    }
    
    /// <summary>
    /// Get current money
    /// </summary>
    public int GetMoney()
    {
        return _currentMoney;
    }
    
    /// <summary>
    /// Get tower config by ID
    /// </summary>
    public TowerConfigSO GetTowerConfig(int towerTypeId)
    {
        foreach (var tower in m_availableTowers)
        {
            if (tower != null && tower.TowerTypeId == towerTypeId)
                return tower;
        }
        return null;
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Debug
    // ─────────────────────────────────────────────────────────────────────────
    
    [ContextMenu("Reset All Cooldowns")]
    private void ResetAllCooldowns()
    {
        var keys = new List<int>(_towerCooldowns.Keys);
        foreach (int id in keys)
        {
            _towerCooldowns[id] = 0f;
        }
        
        foreach (var tower in m_availableTowers)
        {
            if (tower != null)
                OnTowerAvailableChanged?.Invoke(tower);
        }
    }
    
    [ContextMenu("Add 1000 Money")]
    private void Add1000Money()
    {
        AddMoney(1000);
    }
}
