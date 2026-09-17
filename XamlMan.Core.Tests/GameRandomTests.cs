namespace XamlMan.Core.Tests;

public class GameRandomTests
{
    [Test]
    public void SameSeed_ProducesSameSequence()
    {
        GameRandom a = new(1980);
        GameRandom b = new(1980);
        for (int i = 0; i < 1000; i++)
        {
            Assert.That(a.Next(100), Is.EqualTo(b.Next(100)));
        }
    }

    [Test]
    public void DifferentSeeds_Differ()
    {
        GameRandom a = new(1);
        GameRandom b = new(2);
        int same = 0;
        for (int i = 0; i < 100; i++)
        {
            if (a.Next(1000) == b.Next(1000))
            {
                same++;
            }
        }

        Assert.That(same, Is.LessThan(10));
    }

    [TestCase(0)]
    [TestCase(-5)]
    [TestCase(int.MaxValue)]
    public void Next_StaysInRange_AndCoversAllValues(int seed)
    {
        GameRandom random = new(seed);
        int[] counts = new int[4];
        for (int i = 0; i < 4000; i++)
        {
            int value = random.Next(4);
            Assert.That(value, Is.InRange(0, 3));
            counts[value]++;
        }

        Assert.That(counts, Has.All.GreaterThan(800));
    }
}
