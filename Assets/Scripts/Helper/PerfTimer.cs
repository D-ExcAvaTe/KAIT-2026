using Unity.Collections;
using UnityEngine;

public struct PerfTimer
{
    private static double m_startTime;
    private static bool m_isRunning;

    private static NativeList<double> m_flagTimes;
    private static NativeList<FixedString32Bytes> m_flagNames;

    public static void Start(double currTime)
    {
        if (m_isRunning) return;
        
        m_startTime = currTime;
        m_isRunning = true;
        
        m_flagTimes = new NativeList<double>(Allocator.Persistent);
        m_flagNames = new NativeList<FixedString32Bytes>(Allocator.Persistent);
        
        Flag(m_startTime, "Start");
    }

    public static void Flag(double currTime, string flag)
    {
        double elapsedTime = currTime - m_startTime;
        m_flagTimes.Add(elapsedTime);
        m_flagNames.Add(flag);
    }

    public static void Stop(double currTime)
    {
        if (!m_isRunning) return;
        
        Flag(currTime, "End");
        m_isRunning = false;
    }

    public static void Log()
    {
        for (int i = 0; i < m_flagNames.Length; i++)
        {
            if (i == 0)
            {
                Debug.Log($"<color=cyan>------ Start ------</color>");
            }
            else if (i == m_flagNames.Length - 1)
            {
                Debug.Log($"<color=orange>------ End (Total: {m_flagTimes[i] * 1000f:F4} ms) ------</color>");
            }
            else
            {
                Debug.Log($"{m_flagNames[i]} | {(m_flagTimes[i + 1] - m_flagTimes[i]) * 1000f:F4} ms");
            }
        }
    }

    public static void Dispose()
    {
        m_flagTimes.Dispose();
        m_flagNames.Dispose();
    }
}