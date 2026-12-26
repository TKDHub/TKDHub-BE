import { ChangeDetectionStrategy, Component, effect, input, signal, untracked } from '@angular/core';

/** A number that counts up (or down) to its value. */
@Component({
  selector: 'ui-count',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `{{ shown() }}`,
})
export class CountComponent {
  readonly value = input.required<number>();
  readonly shown = signal(0);
  private raf = 0;

  constructor() {
    effect(() => {
      const to = this.value();
      const from = untracked(this.shown);
      cancelAnimationFrame(this.raf);
      if (matchMedia('(prefers-reduced-motion: reduce)').matches || from === to) { this.shown.set(to); return; }
      const start = performance.now(), dur = 800;
      const tick = (now: number) => {
        const t = Math.min(1, (now - start) / dur);
        this.shown.set(Math.round(from + (to - from) * (1 - Math.pow(1 - t, 3))));
        if (t < 1) this.raf = requestAnimationFrame(tick);
      };
      this.raf = requestAnimationFrame(tick);
    });
  }
}
