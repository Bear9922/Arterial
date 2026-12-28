// Runs without the game:  dotnet run --project tests
using System;
using System.Collections.Generic;
using System.Linq;
using Arterial;

void Check(bool ok, string what) { if (!ok) throw new Exception("FAILED: " + what); Console.WriteLine("ok  " + what); }

// Start time and peak of every spurt until the heart stops, at 90 frames a second.
List<(float at, float peak)> Bleed(float arteries, bool dead, out float stopped, float duration = 1f)
{
    var heart = new Heart();
    var spurts = new List<(float at, float peak)>();
    bool flowing = false;
    for (int frame = 0; ; frame++)
    {
        float time = frame / 90f;
        if (time > 300f) { stopped = float.PositiveInfinity; return spurts; }
        float push = heart.Tick(1f / 90f, arteries, dead, duration);
        if (heart.Stopped) { stopped = time; return spurts; }
        if (push > 0f && !flowing) spurts.Add((time, push));
        else if (push > 0f) spurts[^1] = (spurts[^1].at, Math.Max(spurts[^1].peak, push));
        flowing = push > 0f;
    }
}

foreach (var (arteries, dead, name, min, max) in new[] { (1, false, "one artery", 25f, 60f), (2, false, "two arteries", 12f, 35f), (1, true, "killed", 6f, 12f) })
{
    var spurts = Bleed(arteries, dead, out float stopped);
    var gaps = spurts.Zip(spurts.Skip(1), (a, b) => b.at - a.at).ToList();
    Check(spurts[0].at < 0.05f, $"{name}: spurts straight away");
    Check(stopped > min && stopped < max, $"{name}: stops after {stopped:0} s and {spurts.Count} spurts");
    Check(gaps.Zip(gaps.Skip(1), (a, b) => b >= a - 0.03f).All(x => x) && gaps[^1] > gaps[0] * 1.8f, $"{name}: spurts get further apart, {gaps[0]:0.00} s to {gaps[^1]:0.00} s");
    Check(spurts[^2].peak < spurts[0].peak * 0.6f, $"{name}: spurts get weaker, {spurts[0].peak:0.00} to {spurts[^2].peak:0.00}");
}
Bleed(0, false, out float never);
Check(float.IsPositiveInfinity(never), "no artery: the heart keeps going");

Bleed(1, false, out float open);
Bleed(0.25f, false, out float pressed);
Check(pressed > open * 3f, $"a pressed artery: lasts {pressed:0} s instead of {open:0} s");
Bleed(1, false, out float doubled, 2f);
Check(Math.Abs(doubled / open - 2f) < 0.1f, $"duration 200%: lasts {doubled:0} s instead of {open:0} s");
Bleed(1, true, out float dying);
Bleed(1, true, out float dyingLong, 2f);
Check(dyingLong > dying * 1.8f, $"duration 200%, killed: lasts {dyingLong:0} s instead of {dying:0} s");
