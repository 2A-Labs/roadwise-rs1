import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

/**
 * Empty page for routes whose feature does not exist yet.
 * The title is the route's data.titleKey. When a feature is built, replace this component in its route.
 */
@Component({
  selector: 'app-blank-page',
  standalone: false,
  templateUrl: './blank-page.component.html',
  styleUrl: './blank-page.component.scss',
})
export class BlankPageComponent {
  protected readonly titleKey: string = inject(ActivatedRoute).snapshot.data['titleKey'];
}
