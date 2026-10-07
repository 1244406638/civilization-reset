import test from 'node:test';
import assert from 'node:assert/strict';
import { RoundTimeline } from '../room/round-timeline.ts';

function setup(start = 12345) {
    let now = start;
    const timeline = new RoundTimeline(() => now);
    return { timeline, at(ms: number) { now = start + ms; return timeline.advance(); }, raw(value: number) { now = value; return timeline.advance(); } };
}

test('safe period and warning boundaries do not depend on wall-clock epoch', () => {
    const t = setup();
    assert.deepEqual(t.at(0).events, [{second: 0, kind: 'round.started'}]);
    assert.equal(t.at(4999).events.length, 0);
    assert.deepEqual(t.at(5000).events, [{second: 5, kind: 'role.warning'}]);
    assert.equal(t.at(19999).phase, 'safety');
    const active = t.at(20000);
    assert.equal(active.phase, 'normal'); assert.equal(active.tick, 400);
    assert.deepEqual(active.events.map(e => e.kind), ['role.changed', 'objective.assign', 'patrol.enter', 'relic.spawn']);
    assert.equal(t.at(20000).events.length, 0);
});

test('skipped updates deliver every elapsed event once and preserve equal-time ordering', () => {
    const t = setup(); t.at(0);
    const jump = t.at(180000);
    assert.deepEqual(jump.events.filter(e => e.kind === 'role.changed').map(e => e.second), [20,80,140]);
    assert.deepEqual(jump.events.filter(e => e.kind === 'role.warning').map(e => e.second), [5,65,125]);
    assert.deepEqual(jump.events.filter(e => e.kind === 'box.spawn').map(e => e.second), [30,105,180]);
    assert.deepEqual(jump.events.slice(-2).map(e => e.kind), ['box.spawn','submission.open']);
    assert.equal(t.at(180000).events.length, 0);
});

test('final warning and patrol-to-boss handoff follow the FD00 schedule', () => {
    const t = setup(); t.at(200000);
    assert.deepEqual(t.at(225000).events.map(e => e.kind), ['role.warning','boss.warning']);
    assert.equal(t.at(239999).phase, 'normal');
    const final = t.at(240000);
    assert.equal(final.phase, 'final'); assert.equal(final.remaining_ms, 60000);
    assert.deepEqual(final.events.map(e => e.kind), ['role.changed','patrol.leave','boss.enter']);
});

test('freeze at 300 seconds is terminal and emitted once, with bounded tick', () => {
    const t = setup(); t.at(240000);
    assert.equal(t.at(299999).phase, 'final');
    const frozen = t.at(300000);
    assert.equal(frozen.phase, 'frozen'); assert.equal(frozen.tick, 6000); assert.equal(frozen.remaining_ms, 0);
    assert.deepEqual(frozen.events, [{second:300,kind:'round.frozen'}]);
    const later = t.at(900000); assert.equal(later.events.length, 0); assert.equal(later.tick,6000);
});

test('long server stall freezes first rather than replaying unprocessed gameplay', () => {
    const t = setup(); t.at(0);
    assert.deepEqual(t.at(310000).events, [{second:300,kind:'round.frozen'}]);
});

test('invalid/backwards clock cannot consume events or advance state', () => {
    for (const value of [NaN, Infinity, -Infinity, -1]) assert.throws(() => new RoundTimeline(() => value), RangeError);
    const t = setup(); t.at(5000);
    for (const value of [NaN, Infinity, 0]) assert.throws(() => t.raw(value), RangeError);
    assert.deepEqual(t.at(20000).events.map(e => e.kind), ['role.changed','objective.assign','patrol.enter','relic.spawn']);
});

test('returned snapshots and events cannot mutate future rooms', () => {
    const value = setup().at(5000);
    assert.ok(Object.isFrozen(value)); assert.ok(Object.isFrozen(value.events));
    assert.ok(value.events.every(Object.isFrozen));
    assert.throws(() => { (value.events[0] as any).kind = 'tampered'; }, TypeError);
    assert.equal(setup().at(0).events[0].kind, 'round.started');
});
