namespace XamlMan.Core.Tests;

public class FixedStepClockTests
{
    private const double Step = 1.0 / 60;

    [Test]
    public void Advance_WithoutEnoughTime_RunsNoStep()
    {
        FixedStepClock clock = new(Step, maxStepsPerFrame: 5);
        clock.Advance(Step);

        Assert.That(clock.Advance(Step / 8), Is.EqualTo(0));
        Assert.That(clock.Advance(Step / 8), Is.EqualTo(0));
    }

    [Test]
    public void Advance_AccumulatesTime()
    {
        FixedStepClock clock = new(Step, maxStepsPerFrame: 5);
        int steps = 0;

        for (int i = 0; i < 300; i++)
        {
            steps += clock.Advance(Step / 3);
        }

        Assert.That(steps, Is.EqualTo(100).Within(2));
    }

    [Test]
    public void Advance_ClampsCatchUp_AndDoesNotBank()
    {
        FixedStepClock clock = new(Step, maxStepsPerFrame: 5);
        clock.Advance(Step);

        Assert.That(clock.Advance(1.0), Is.EqualTo(5));
        Assert.That(clock.Advance(Step), Is.EqualTo(1));
        Assert.That(clock.Advance(Step), Is.EqualTo(1));
    }

    [TestCase(60.0)]
    [TestCase(59.94)]
    [TestCase(60.06)]
    public void SixtyHertzDisplay_RunsOneStepPerFrame(double refreshRate)
    {
        // The frame callback runs on the refresh grid with jitter. A plain accumulator flips between 0 and 2 steps
        // once its leftover time sits on a step boundary; the cadence here must stay at one step per frame.
        int[] histogram = RunFrames(refreshRate, jitterSeconds: 0.002, frames: 3600);

        // A display that is not exactly 60 Hz needs a handful of skipped or doubled steps per minute to stay in
        // real time; everything else must be one step per frame.
        Assert.That(histogram[1], Is.GreaterThanOrEqualTo(3590));
        Assert.That(histogram[2], Is.LessThanOrEqualTo(5));
        Assert.That(histogram[0], Is.LessThanOrEqualTo(5));
    }

    [Test]
    public void OneHundredTwentyHertzDisplay_RunsAStepEveryOtherFrame()
    {
        int[] histogram = RunFrames(120, jitterSeconds: 0.001, frames: 3600);
        int steps = TotalSteps(histogram);

        Assert.That(steps, Is.EqualTo(1800).Within(4));
        Assert.That(histogram[2], Is.LessThanOrEqualTo(60));
    }

    [Test]
    public void ThirtyHertzDisplay_RunsTwoStepsPerFrame()
    {
        int[] histogram = RunFrames(30, jitterSeconds: 0.002, frames: 900);

        Assert.That(histogram[2], Is.GreaterThanOrEqualTo(890));
    }

    [TestCase(62.5)]
    [TestCase(57.0)]
    [TestCase(75.0)]
    public void OffGridRefreshRate_KeepsRealTimeSpeed(double refreshRate)
    {
        int frames = 3600;
        int[] histogram = RunFrames(refreshRate, jitterSeconds: 0.001, frames: frames);
        double seconds = frames / refreshRate;

        // Snapping frame times must not distort the game speed.
        Assert.That(TotalSteps(histogram), Is.EqualTo(seconds * 60).Within(seconds * 60 * 0.005));
    }

    [TestCase(4.0)]
    [TestCase(5.0)]
    [TestCase(12.0)]
    public void LowFrameRate_DownToTheCatchUpLimit_KeepsRealTimeSpeed(double refreshRate)
    {
        // A slow device must play in real time with fewer frames, not in slow motion.
        int frames = 240;
        int[] histogram = RunFrames(refreshRate, jitterSeconds: 0.002, frames: frames, maxStepsPerFrame: Game.MaxTicksPerFrame);
        double seconds = frames / refreshRate;

        Assert.That(TotalSteps(histogram), Is.EqualTo(seconds * 60).Within(seconds * 60 * 0.01));
    }

    [Test]
    public void StallLongerThanTheCatchUpLimit_RunsTheLimitAndDropsTheRest()
    {
        FixedStepClock clock = new(Step, Game.MaxTicksPerFrame);
        clock.Advance(Step);

        Assert.That(clock.Advance(1.0), Is.EqualTo(Game.MaxTicksPerFrame));
        Assert.That(clock.Advance(Step), Is.EqualTo(1));
        Assert.That(clock.Advance(Step), Is.EqualTo(1));
    }

    [Test]
    public void FrameSpike_IsAbsorbedWithoutLosingTheCadence()
    {
        FixedStepClock clock = new(Step, maxStepsPerFrame: 5);
        for (int i = 0; i < 60; i++)
        {
            clock.Advance(Step);
        }

        // A 40 ms hitch, then the display catches back up to its grid.
        int spikeSteps = clock.Advance(0.04);
        int recoverySteps = clock.Advance((Step * 3) - 0.04);

        Assert.That(spikeSteps + recoverySteps, Is.EqualTo(3));
        Assert.That(clock.Advance(Step), Is.EqualTo(1));
        Assert.That(clock.Advance(Step), Is.EqualTo(1));
    }

    [Test]
    public void Reset_StartsTheCadenceOver()
    {
        FixedStepClock clock = new(Step, maxStepsPerFrame: 5);
        clock.Advance(Step);
        clock.Advance(Step * 0.99);
        clock.Reset();

        Assert.That(clock.Advance(Step), Is.EqualTo(0));
        Assert.That(clock.Advance(Step), Is.EqualTo(1));
        Assert.That(clock.Advance(Step), Is.EqualTo(1));
    }

    private static int TotalSteps(int[] histogram)
    {
        int steps = 0;
        for (int i = 0; i < histogram.Length; i++)
        {
            steps += i * histogram[i];
        }

        return steps;
    }

    /// <summary>Runs frames whose callbacks land on the refresh grid with bounded jitter.</summary>
    private static int[] RunFrames(double refreshRate, double jitterSeconds, int frames, int maxStepsPerFrame = 5)
    {
        FixedStepClock clock = new(Step, maxStepsPerFrame);
        GameRandom random = new(7);
        int[] histogram = new int[maxStepsPerFrame + 1];
        double period = 1 / refreshRate;
        double previous = 0;

        for (int frame = 1; frame <= frames; frame++)
        {
            double jitter = ((random.Next(1000) / 999.0) - 0.5) * 2 * jitterSeconds;
            double now = (frame * period) + jitter;
            histogram[Math.Min(clock.Advance(now - previous), histogram.Length - 1)]++;
            previous = now;
        }

        return histogram;
    }
}
