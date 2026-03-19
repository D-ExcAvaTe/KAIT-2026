using System;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TDF.Selection
{
    public class OptionUI : MonoBehaviour
    {
        [SerializeField] private Button m_button;
        [SerializeField] private Image m_image;

        private Action<Entity> m_callback;
        private Entity m_entity;

        private void Awake()
        {
            m_button.onClick.AddListener(OnChosen);
        }

        public void Initialize(Action<Entity> callback, Entity entity, Sprite sprite = null)
        {
            m_callback = callback;
            m_entity = entity;
            
            if (sprite) m_image.sprite = sprite;
        }

        public void OnChosen()
        {
            m_callback?.Invoke(m_entity);
        }
    }
}