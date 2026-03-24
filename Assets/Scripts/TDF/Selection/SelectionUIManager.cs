using System;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace TDF.Selection
{
    [Serializable]
    public struct OptionSprite
    {
        public OptionType Type;
        public Sprite Sprite;
    }
    
    public class SelectionUIManager : MonoBehaviour
    {
        [SerializeField] SelectionUI m_selectionUIPrefab;

        [SerializeField] OptionSprite[] m_optionSprites;
        
        private SelectionUI m_selectionUIInstance;
        private Camera m_camera;
        private Dictionary<OptionType, Sprite> m_optionSpriteDictionary;
        private LocalTransform m_selectedTransform;

        private void Awake()
        {
            m_camera = Camera.main;
            
            m_optionSpriteDictionary = new Dictionary<OptionType, Sprite>();
            foreach (var optionSprite in m_optionSprites)
            {
                m_optionSpriteDictionary.TryAdd(optionSprite.Type, optionSprite.Sprite);
            }
        }

        private void Start()
        {
            SelectionManager.Instance.OnSelectionChanged += HandleSelection;
        }
        
        private void OnDestroy()
        {
            SelectionManager.Instance.OnSelectionChanged -= HandleSelection;
        }

        private void Update()
        {
            UpdateUIPosition();
        }

        
        public Sprite GetOptionSprite(OptionType optionType)
        {
            bool hasOption = m_optionSpriteDictionary.TryGetValue(optionType, out Sprite sprite);
            return hasOption ? sprite : null;
        }

        private void UpdateUIPosition()
        {
            if (m_selectionUIInstance == null) return;
            if (m_selectionUIInstance.gameObject.activeSelf)
            {
                m_selectionUIInstance.SetPositionOnCanvas(
                    m_camera.WorldToScreenPoint(m_selectedTransform.Position));
            }
        }
        
        private void HandleSelection(Entity entity, SelectionManager.SelectionType type)
        {
            if (type == SelectionManager.SelectionType.None)
            {
                CloseSelectionUI(entity);
                return;
            }
            
            if (World.DefaultGameObjectInjectionWorld.EntityManager.HasComponent<SelectOption>(entity))
            {
                SpawnSelectionUI(entity);
            }
        }

        private void SpawnSelectionUI(Entity entity)
        {
            var em = World.DefaultGameObjectInjectionWorld.EntityManager;
            LocalTransform localTransform = em.GetComponentData<LocalTransform>(entity);
            
            SelectionUI uiInstance = GetSelectionUI();
            uiInstance.Initialize(this, entity);
            
            m_selectionUIInstance = uiInstance;
            m_selectedTransform = localTransform;
        }

        private void CloseSelectionUI(Entity _)
        {
            if (m_selectionUIInstance == null) return;
            m_selectionUIInstance.ReleaseOptions();
            m_selectionUIInstance.gameObject.SetActive(false);
        }

        private SelectionUI GetSelectionUI()
        {
            if (m_selectionUIInstance) 
            {
                m_selectionUIInstance.gameObject.SetActive(true);
                return m_selectionUIInstance;
            }
            
            SelectionUI uiInstance = Instantiate(m_selectionUIPrefab, transform);
            return uiInstance;
        }
    }
}