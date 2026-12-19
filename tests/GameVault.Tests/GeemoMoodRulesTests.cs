using GameVault.Core;

namespace GameVault.Tests;

public sealed class GeemoMoodRulesTests
{
    private static readonly MoodContext Quiet = new();

    [Fact]
    public void WhatMattersMostWins()
    {
        Assert.Equal(GeemoMood.Idle, GeemoMoods.For(Quiet));
        var everything = new MoodContext(Recap: true, Running: true, Problem: true, Working: true, Greeting: true, Cheeky: true, SinceLastPlayed: TimeSpan.FromDays(30));
        Assert.Equal(GeemoMood.Party, GeemoMoods.For(everything));
        Assert.Equal(GeemoMood.Playing, GeemoMoods.For(everything with { Recap = false }));
        var stopped = everything with { Recap = false, Running = false };
        Assert.Equal(GeemoMood.Problem, GeemoMoods.For(stopped));
        Assert.Equal(GeemoMood.Working, GeemoMoods.For(stopped with { Problem = false }));
        Assert.Equal(GeemoMood.Hello, GeemoMoods.For(stopped with { Problem = false, Working = false }));
        Assert.Equal(GeemoMood.Resting, GeemoMoods.For(stopped with { Problem = false, Working = false, Greeting = false }));
    }

    [Fact]
    public void HeSleepsOnlyAfterAWeekWithoutPlay()
    {
        Assert.Equal(GeemoMood.Idle, GeemoMoods.For(Quiet with { SinceLastPlayed = TimeSpan.FromDays(6.9) }));
        Assert.Equal(GeemoMood.Resting, GeemoMoods.For(Quiet with { SinceLastPlayed = TimeSpan.FromDays(7) }));
        Assert.Equal(GeemoMood.Cheeky, GeemoMoods.For(Quiet with { Cheeky = true }));
    }

    [Fact]
    public void OnlyOpenEyesBlink()
    {
        Assert.True(GeemoMoods.Blinks(GeemoMood.Idle));
        Assert.False(GeemoMoods.Blinks(GeemoMood.Resting));
        Assert.False(GeemoMoods.Blinks(GeemoMood.Party));
    }
}
