using Raidiance.Connecting;

namespace Raidiance.Tests;

public class PortOpeningTests
{
    private readonly RouterCalls _calls = new();

    [Fact]
    public void The_answer_of_the_router_arrives_once_it_has_come()
    {
        var router = new FakeRouter(new RouterAnswer(IsOpen: true, "203.0.113.5", null));
        var opening = new PortOpening(router, 7000, _calls);

        opening.Start();
        router.OpenCalled.Wait();

        var answer = WaitForAnswer(opening);
        Assert.True(answer.IsOpen);
        Assert.Equal("203.0.113.5", answer.InternetAddress);
        Assert.Null(opening.TakeAnswer());
    }

    [Fact]
    public void The_port_closes_when_hosting_stops()
    {
        var router = new FakeRouter(new RouterAnswer(true, null, null));
        var opening = new PortOpening(router, 7000, _calls);
        opening.Start();
        WaitForAnswer(opening);

        opening.Stop();

        Assert.True(_calls.WaitForAll(TimeSpan.FromSeconds(5)));
        Assert.Equal([7000], router.Closed);
    }

    [Fact]
    public void A_port_that_the_router_did_not_open_is_not_closed()
    {
        var router = new FakeRouter(new RouterAnswer(false, null, "No router answered"));
        var opening = new PortOpening(router, 7000, _calls);
        opening.Start();
        Assert.Equal("No router answered", WaitForAnswer(opening).Problem);

        opening.Stop();

        Assert.True(_calls.WaitForAll(TimeSpan.FromSeconds(5)));
        Assert.Empty(router.Closed);
    }

    [Fact]
    public void Stopping_while_the_router_is_still_opening_closes_the_port_when_it_opens()
    {
        var router = new FakeRouter(new RouterAnswer(true, null, null)) { HoldsOpen = true };
        var opening = new PortOpening(router, 7000, _calls);
        opening.Start();
        router.OpenCalled.Wait();

        opening.Stop();
        Assert.Empty(router.Closed);
        router.LetOpenFinish.Set();

        Assert.True(_calls.WaitForAll(TimeSpan.FromSeconds(5)));
        Assert.Equal([7000], router.Closed);
    }

    [Fact]
    public void Stopping_while_the_game_still_looks_for_the_router_leaves_the_port_alone_at_once()
    {
        var router = new FakeRouter(new RouterAnswer(true, null, null)) { NeverFindsRouter = true };
        var opening = new PortOpening(router, 7000, _calls);
        opening.Start();
        router.OpenCalled.Wait();

        opening.Stop();

        Assert.True(_calls.WaitForAll(TimeSpan.FromSeconds(5)));
        Assert.Null(opening.TakeAnswer());
        Assert.Equal(["open"], router.Calls);
    }

    [Fact]
    public void Hosting_again_opens_the_port_only_after_the_previous_hosting_has_closed_it()
    {
        var router = new FakeRouter(new RouterAnswer(true, null, null)) { HoldsClose = true };
        var before = new PortOpening(router, 7000, _calls);
        before.Start();
        WaitForAnswer(before);
        before.Stop();
        router.CloseCalled.Wait();

        var after = new PortOpening(router, 7000, _calls);
        after.Start();
        Assert.False(_calls.WaitForAll(TimeSpan.FromMilliseconds(100)));
        Assert.Equal(["open", "close"], router.Calls);
        router.LetCloseFinish.Set();

        Assert.True(WaitForAnswer(after).IsOpen);
        Assert.Equal(["open", "close", "open"], router.Calls);
    }

    [Fact]
    public void Quitting_waits_for_earlier_hosting_too()
    {
        var router = new FakeRouter(new RouterAnswer(true, null, null)) { HoldsClose = true };
        var before = new PortOpening(router, 7000, _calls);
        before.Start();
        WaitForAnswer(before);
        before.Stop();

        var after = new PortOpening(router, 7000, _calls);
        after.Start();
        after.Stop();

        Assert.False(_calls.WaitForAll(TimeSpan.FromMilliseconds(100)));
        router.LetCloseFinish.Set();
        Assert.True(_calls.WaitForAll(TimeSpan.FromSeconds(5)));
        Assert.Equal(["open", "close"], router.Calls);
    }

    [Fact]
    public void An_answer_that_comes_after_stopping_is_dropped()
    {
        var router = new FakeRouter(new RouterAnswer(true, null, null)) { HoldsOpen = true };
        var opening = new PortOpening(router, 7000, _calls);
        opening.Start();
        router.OpenCalled.Wait();
        opening.Stop();
        router.LetOpenFinish.Set();
        _calls.WaitForAll(TimeSpan.FromSeconds(5));

        Assert.Null(opening.TakeAnswer());
    }

    [Fact]
    public void Waiting_for_a_slow_router_ends_at_the_limit()
    {
        var router = new FakeRouter(new RouterAnswer(true, null, null)) { HoldsOpen = true };
        var opening = new PortOpening(router, 7000, _calls);
        opening.Start();
        router.OpenCalled.Wait();
        opening.Stop();

        Assert.False(_calls.WaitForAll(TimeSpan.FromMilliseconds(50)));
        router.LetOpenFinish.Set();
    }

    [Fact]
    public void A_router_that_throws_gives_a_problem_and_not_a_crash()
    {
        var router = new FakeRouter(new RouterAnswer(true, null, null)) { Throws = true };
        var opening = new PortOpening(router, 7000, _calls);

        opening.Start();

        Assert.False(WaitForAnswer(opening).IsOpen);
    }

    [Fact]
    public void Stopping_without_a_start_does_nothing()
    {
        var opening = new PortOpening(new FakeRouter(new RouterAnswer(true, null, null)), 7000, _calls);
        opening.Stop();
        Assert.True(_calls.WaitForAll(TimeSpan.FromMilliseconds(50)));
    }

    private static RouterAnswer WaitForAnswer(PortOpening opening)
    {
        var until = DateTime.UtcNow.AddSeconds(5);
        while (DateTime.UtcNow < until)
        {
            if (opening.TakeAnswer() is { } answer)
            {
                return answer;
            }

            Thread.Sleep(5);
        }

        throw new TimeoutException("no answer");
    }

    private sealed class FakeRouter(RouterAnswer answer) : IRouter
    {
        private readonly List<string> _calls = [];
        private readonly List<int> _closed = [];

        public bool HoldsOpen { get; init; }
        public bool HoldsClose { get; init; }
        public bool NeverFindsRouter { get; init; }
        public bool Throws { get; init; }
        public ManualResetEventSlim OpenCalled { get; } = new();
        public ManualResetEventSlim LetOpenFinish { get; } = new();
        public ManualResetEventSlim CloseCalled { get; } = new();
        public ManualResetEventSlim LetCloseFinish { get; } = new();
        public IReadOnlyList<string> Calls => Copy(_calls);
        public IReadOnlyList<int> Closed => Copy(_closed);

        public RouterAnswer Open(int port, CancellationToken stopped)
        {
            Remember(_calls, "open");
            OpenCalled.Set();
            if (NeverFindsRouter)
            {
                stopped.WaitHandle.WaitOne();
                stopped.ThrowIfCancellationRequested();
            }

            if (HoldsOpen)
            {
                LetOpenFinish.Wait();
            }

            return Throws ? throw new InvalidOperationException("broken") : answer;
        }

        public void Close(int port)
        {
            Remember(_calls, "close");
            CloseCalled.Set();
            if (HoldsClose)
            {
                LetCloseFinish.Wait();
            }

            Remember(_closed, port);
        }

        private static void Remember<T>(List<T> list, T one)
        {
            lock (list)
            {
                list.Add(one);
            }
        }

        private static IReadOnlyList<T> Copy<T>(List<T> list)
        {
            lock (list)
            {
                return [.. list];
            }
        }
    }
}
