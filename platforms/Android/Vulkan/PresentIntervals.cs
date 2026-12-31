using System.Diagnostics;
using System.Text;

namespace Ncma.AndroidHost;

// Measure successful present returns on one surface, never GPU or scan-out time.
// Windows of 600 intervals keep logcat traffic and per-frame allocations bounded.
internal sealed class PresentIntervals
{
    private readonly int[] bins=new int[501]; // upper bounds in 0.5 ms, 500 = overflow
    private long previous,total,maximum;
    private int? generation;
    private int count,slow,run,longest,window;

    internal void Presented(int? playGeneration)
    {
        long now=Stopwatch.GetTimestamp();
        if (playGeneration is null || playGeneration!=generation)
        {
            generation=playGeneration;
            previous=now;
            run=0;
            return;
        }
        long ticks=now-previous;
        previous=now;
        total+=ticks;
        maximum=Math.Max(maximum,ticks);
        bins[(int)Math.Min(500,Math.Ceiling(ticks*2000d/Stopwatch.Frequency))]++;
        if (ticks*30>Stopwatch.Frequency)
        {
            slow++;
            longest=Math.Max(longest,++run);
        }
        else run=0;
        if (++count<600) return;
        var text=new StringBuilder();
        for (int i=0;i<bins.Length;i++)
        {
            if (bins[i]==0) continue;
            if (text.Length>0) text.Append(',');
            text.Append(i).Append(':').Append(bins[i]);
        }
        MainActivity.Log($"pacing={++window} n={count} us={Micros(total)} maxUs={Micros(maximum)} slow={slow} longest={longest} halfMs={text}");
        Array.Clear(bins);
        count=slow=0;
        longest=run;
        total=maximum=0;
    }

    private static long Micros(long ticks) => (long)Math.Round(ticks*1_000_000d/Stopwatch.Frequency);
}
