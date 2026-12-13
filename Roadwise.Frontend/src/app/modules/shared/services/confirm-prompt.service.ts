import { inject, Injectable } from '@angular/core';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { map, Observable } from 'rxjs';
import {
  ConfirmPromptComponent,
  ConfirmPromptOptions
} from '../components/confirm-prompt/confirm-prompt.component';

/**
 * Opens the confirm prompt in the new design.
 *   this.confirmPrompt.confirm({ titleKey, messageKey, confirmKey }).pipe(filter(Boolean), ...)
 */
@Injectable({
  providedIn: 'root'
})
export class ConfirmPromptService {
  private dialog = inject(MatDialog);

  /** Opens the prompt; use the returned ref when the page must close it itself (e.g. the test timer ran out). */
  open(options: ConfirmPromptOptions): MatDialogRef<ConfirmPromptComponent, boolean> {
    return this.dialog.open<ConfirmPromptComponent, ConfirmPromptOptions, boolean>(ConfirmPromptComponent, {
      data: options,
      width: '400px',
      maxWidth: 'calc(100vw - 32px)',
      // the card draws itself; these classes remove Material's own background and darken the page (styles.scss)
      panelClass: 'rw-prompt-panel',
      backdropClass: 'rw-prompt-backdrop',
      autoFocus: 'first-tabbable'
    });
  }

  /** true when the user confirmed; Cancel, Escape and a click outside give false. */
  confirm(options: ConfirmPromptOptions): Observable<boolean> {
    return this.open(options).afterClosed().pipe(map((confirmed) => confirmed === true));
  }
}
