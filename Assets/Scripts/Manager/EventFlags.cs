using UnityEngine;

public static class EventFlags
{
    public static readonly IFlag TargetUpdated = new Flag();
    public static readonly IFlag FlowFieldCreated = new Flag();

    public interface IFlag
    {
        public bool IsRaised { get; }
        public void RaiseOneFrame();
    }

    private class Flag : IFlag
    {
        public bool IsRaised => m_isRaised;
        private bool m_isRaised;

        public Flag()
        {
            m_isRaised = false;
        }

        public async void RaiseOneFrame()
        {
            m_isRaised = true;
            await Awaitable.EndOfFrameAsync();
            m_isRaised = false;
        }
    }
}