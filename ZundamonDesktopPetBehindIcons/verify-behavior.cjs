// Numerical checks of the actual pure C# functions; not a Unity compilation test.
const fs = require('node:fs');
const assert = require('node:assert/strict');
const path = require('node:path');
const source = fs.readFileSync(path.join(__dirname, 'Assets/DesktopPet/Scripts/ZundamonNaturalBehavior.cs'), 'utf8');
const Mathf = {
    Max: Math.max,
    Exp: Math.exp,
    Lerp: (a, b, t) => a + (b - a) * Math.min(1, Math.max(0, t)),
    SmoothStep: (a, b, t) => {
        t = Math.min(1, Math.max(0, t));
        return a + (b - a) * t * t * (3 - 2 * t);
    }
};
function body(name) {
    const start = source.indexOf('{', source.indexOf('float ' + name + '('));
    assert(start >= 0, name + ' missing');
    let depth = 1, end = start + 1;
    while (depth && end < source.length) {
        if (source[end] === '{') depth++;
        if (source[end] === '}') depth--;
        end++;
    }
    return source.slice(start + 1, end - 1).replace(/(\d(?:[\d.]*))f\b/g, '$1');
}
const ease = new Function('Mathf', 'current', 'target', 'rise', 'fall', 'dt', body('EaseEmotion')).bind(null, Mathf);
function simulate(fps, from, target, seconds) {
    let value = from;
    for (let i = 0; i < fps * seconds; i++) {
        const next = ease(value, target, 0.28, 1.2, 1 / fps);
        assert(next >= Math.min(value, target) && next <= Math.max(value, target), 'overshoot');
        value = next;
    }
    return value;
}
for (const fps of [30, 60, 144]) {
    assert(Math.abs(simulate(fps, 0, 1, 1) - (1 - Math.exp(-1 / 0.28))) < 1e-10);
    assert(Math.abs(simulate(fps, 1, 0, 1) - Math.exp(-1 / 1.2)) < 1e-10);
}
assert(ease(0.4, 1, 0.28, 1.2, 0) === 0.4);
assert(Number.isFinite(ease(0, 1, 0, 0, 0.016)), 'zero time constants');
const surprise = new Function('Mathf', 'now', '_surpriseStartedAt', 'surpriseDuration', '_surpriseAmplitude', body('GetSurpriseWeight')).bind(null, Mathf);
for (const amplitude of [0.3, 0.65, 1]) {
    assert(surprise(-0.1, 0, 0.72, amplitude) === 0);
    assert(surprise(0.72, 0, 0.72, amplitude) === 0);
    for (let i = 0; i <= 720; i++) {
        const value = surprise(i / 1000, 0, 0.72, amplitude);
        assert(value >= 0 && value <= amplitude + 1e-12, 'surprise bounds');
    }
}
console.log('PASS: emotion rise/fade at 30/60/144 fps, no overshoot, zero-duration guard, surprise bounds/endpoints.');
