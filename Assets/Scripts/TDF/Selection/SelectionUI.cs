using System;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Pool;

namespace TDF.Selection
{
    public class SelectionUI : MonoBehaviour
    {
        [SerializeField] private Vector3 m_offset = new Vector3(300, 100, 0);
        [SerializeField] private Transform m_optionContainer,m_allContainer;
        [SerializeField] private OptionUI m_optionPrefab;
        
        private SelectionUIManager m_manager;
        private ObjectPool<OptionUI> m_optionPool;

        private List<OptionUI> m_optionsToRelease;
        private Camera m_camera;
        
        private EntityManager m_entityManager;
        private Canvas m_canvas;

        private void Awake()
        {
            m_canvas = GetComponent<Canvas>();
            m_camera = Camera.main;
            m_canvas.worldCamera = m_camera;
        }

        public void Initialize(SelectionUIManager manager, Entity entity)
        {
            m_manager = manager;
            m_entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;

            if (m_optionPool == null) CreateOptionPool();
            CreateOptions(entity);
        }

        public void SetPositionOnCanvas(Vector3 position)
        {
            m_allContainer.position = position + m_offset * m_canvas.scaleFactor;
        }

        private void CreateOptionPool()
        {
            m_optionPool = new ObjectPool<OptionUI>(
                createFunc: () => Instantiate(m_optionPrefab, m_optionContainer),
                actionOnGet: option =>
                {
                     option.gameObject.SetActive(true);
                     option.transform.SetAsLastSibling();
                },
                actionOnRelease: option => option.gameObject.SetActive(false),
                defaultCapacity: 5,
                maxSize: 10
                );
        }

        private void CreateOptions(Entity entity)
        {
            DynamicBuffer<SelectOption> options = m_entityManager.GetBuffer<SelectOption>(entity);
            m_optionsToRelease = new List<OptionUI>();

            foreach (SelectOption option in options)
            {
                OptionUI optionInstance = m_optionPool.Get();
                Action<Entity> callback = GetAction(option.OptionType);
                optionInstance.Initialize(callback, entity, m_manager.GetOptionSprite(option.OptionType));

                m_optionsToRelease.Add(optionInstance);
            }
        }

        private Action<Entity> GetAction(OptionType optionType)
        {
            switch (optionType)
            {
                case OptionType.Inspect:
                    return Inspect;
                case OptionType.Upgrade:
                    return Upgrade;
                case OptionType.Remove:
                    return Remove;
                default:
                    return Inspect;
            }
        }

        private void Inspect(Entity entity)
        {
            Debug.Log("Inspect");
        }

        private void Upgrade(Entity entity)
        {
            TowerData towerData = m_entityManager.GetComponentData<TowerData>(entity);
            towerData.ShouldUpgrade = true;
            m_entityManager.SetComponentData(entity, towerData);
        }

        private void Remove(Entity entity)
        {
            TowerData towerData = m_entityManager.GetComponentData<TowerData>(entity);
            towerData.ShouldRemove = true;
            m_entityManager.SetComponentData(entity, towerData);
        }
        
        public void ReleaseOptions()
        {
            if (m_optionPool == null || m_optionsToRelease == null) return;
            foreach (OptionUI option in m_optionsToRelease)
            {
                m_optionPool.Release(option);
            }

            m_optionPool.Clear();
        }

    }
}