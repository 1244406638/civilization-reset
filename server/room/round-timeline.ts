import { DurationSeconds, Events, SafetyEndsSeconds, FinalStartsSeconds, TickRate } from '../shared/rules-generated.ts';
import type { ScheduledEvent } from '../shared/rules-generated.ts';

export interface TimelineSnapshot {
    readonly tick: number;
    readonly elapsed_ms: number;
    readonly remaining_ms: number;
    readonly phase: 'safety' | 'normal' | 'final' | 'frozen';
    readonly events: readonly ScheduledEvent[];
}

/** Server-internal monotonic clock. Never construct from client-supplied time. */
export class RoundTimeline {
    private readonly clock: () => number;
    private readonly started: number;
    private last: number;
    private cursor = 0;
    private frozen = false;

    constructor(clock: () => number) {
        const now = clock();
        if (!Number.isFinite(now) || now < 0) throw new RangeError('Invalid server clock');
        this.clock = clock;
        this.started = now;
        this.last = now;
    }

    advance(): TimelineSnapshot {
        const now = this.clock();
        if (!Number.isFinite(now) || now < this.last) throw new RangeError('Server clock moved backwards or is invalid');
        this.last = now;
        const elapsed = Math.min(DurationSeconds * 1000, now - this.started);
        const due: ScheduledEvent[] = [];
        // FD26: freeze precedes every other operation, including overdue events.
        if (elapsed >= DurationSeconds * 1000) {
            if (!this.frozen) due.push(Events[Events.length - 1]);
            this.frozen = true;
            this.cursor = Events.length;
        } else {
            while (this.cursor < Events.length && Events[this.cursor].second * 1000 <= elapsed)
                due.push(Events[this.cursor++]);
        }
        return Object.freeze({
            tick: Math.floor(elapsed * TickRate / 1000),
            elapsed_ms: elapsed,
            remaining_ms: DurationSeconds * 1000 - elapsed,
            phase: this.frozen ? 'frozen' : elapsed < SafetyEndsSeconds * 1000 ? 'safety' : elapsed < FinalStartsSeconds * 1000 ? 'normal' : 'final',
            events: Object.freeze(due),
        });
    }
}
