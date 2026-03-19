using System;
using Unity.Entities;
using UnityEngine;

namespace TDF.Selection
{
    public class SelectableAuthoring : MonoBehaviour
    {
        public SelectOption[] Options;

        class Baker : Baker<SelectableAuthoring>
        {
            public override void Bake(SelectableAuthoring authoring)
            {
                Entity entity = GetEntity(TransformUsageFlags.None);
                DynamicBuffer<SelectOption> options = AddBuffer<SelectOption>(entity);
                foreach (SelectOption option in authoring.Options)
                {
                    options.Add(new SelectOption { OptionType = option.OptionType });
                }
            }
        }
    }

    [Serializable]
    public struct SelectOption : IBufferElementData
    {
        public OptionType OptionType;
    }
    
    public enum OptionType : byte
    {
        Inspect,
        Upgrade,
        Remove,
    }

}