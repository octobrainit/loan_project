import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * Generic page header rendering a title, an optional subtitle, and an optional
 * actions slot (projected content). Reused by feature pages to keep headings
 * visually consistent.
 */
@Component({
  selector: 'app-page-header',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="page-header">
      <div class="page-header__titles">
        <h1 class="page-header__title">{{ title() }}</h1>
        @if (subtitle()) {
          <p class="page-header__subtitle">{{ subtitle() }}</p>
        }
      </div>
      <div class="page-header__actions">
        <ng-content></ng-content>
      </div>
    </header>
  `,
  styleUrl: './page-header.component.scss',
})
export class PageHeaderComponent {
  /** Main heading text. */
  readonly title = input.required<string>();
  /** Optional secondary line shown beneath the title. */
  readonly subtitle = input<string>('');
}
