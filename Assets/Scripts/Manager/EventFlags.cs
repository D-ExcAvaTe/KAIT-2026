using UnityEngine;

public static class EventFlags
{
    public static Flag TargetUpdated = new Flag();

    public class Flag
    {
        public bool Value => m_value;
        private bool m_value;

        public Flag()
        {
            m_value = false;
        }

        public async void RaiseOneFrame()
        {
            m_value = true;
            await Awaitable.EndOfFrameAsync();
            m_value = false;
        }
    }
}