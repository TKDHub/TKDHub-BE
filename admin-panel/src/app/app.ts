import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ConfirmComponent, ToastsComponent } from './ui/overlays';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, ToastsComponent, ConfirmComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<router-outlet /><ui-toasts /><ui-confirm />`,
})
export class App {}
