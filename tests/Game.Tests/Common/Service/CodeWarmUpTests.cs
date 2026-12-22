using Game.Game.Common.Service;
using NUnit.Framework;

namespace Game.Tests.Common.Service;

[TestFixture]
public class CodeWarmUpTests
{
    private static bool _isInstanceMade;

    // A static constructor: it notes whether the warm-up was already over when it ran.
    private static class Probe
    {
        public static readonly bool IsMadeAfterTheWarmUp;

        static Probe()
        {
            IsMadeAfterTheWarmUp = _isWarmUpOver;
        }

        public static void Call()
        {
            _isCalled = true;
        }
    }

    // A static field's initializer and no static constructor: the runtime may then run it any time before the
    // field's first read — compiling Read() must not be that time.
    private static class FieldProbe
    {
        private static readonly bool IsMadeAfterTheWarmUp = _isWarmUpOver;

        public static bool Read()
        {
            return IsMadeAfterTheWarmUp;
        }
    }

    private class InstanceProbe
    {
        public InstanceProbe()
        {
            _isInstanceMade = true;
        }
    }

    private static bool _isCalled;
    private static bool _isWarmUpOver;

    [Test]
    public void Run_CompilesTheGamesMethods()
    {
        Assert.That(CodeWarmUp.Run(typeof(CodeWarmUp).Assembly), Is.GreaterThan(300));
    }

    // Compiled only: a method called or a constructor run on the worker thread (a static one too: it may make engine
    // objects) would change the game behind its back.
    [Test]
    public void Run_CallsNothing()
    {
        _isCalled = false;
        _isInstanceMade = false;

        Assert.That(CodeWarmUp.Run(typeof(CodeWarmUpTests).Assembly), Is.GreaterThan(0));
        _isWarmUpOver = true;

        Assert.That(_isCalled, Is.False);
        Assert.That(_isInstanceMade, Is.False);
        Assert.That(Probe.IsMadeAfterTheWarmUp, Is.True, "the static constructor waited for this read");
        Assert.That(FieldProbe.Read(), Is.True, "the static field's initializer waited for this read");
        Assert.That(new InstanceProbe(), Is.Not.Null);
        Assert.That(_isInstanceMade, Is.True, "the probes do work when really used");
    }
}
