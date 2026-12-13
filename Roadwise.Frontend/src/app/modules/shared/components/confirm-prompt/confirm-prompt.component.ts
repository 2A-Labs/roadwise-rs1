import { Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';

/** What the prompt shows. Texts are translation keys, except `warning`, which is already translated. */
export interface ConfirmPromptOptions {
  titleKey: string;
  messageKey: string;
  /** values for {{...}} in the title and message, e.g. { title: 'Test 1' } */
  params?: Record<string, unknown>;
  /** an extra line in amber under the message, e.g. "Unanswered questions: 2." */
  warning?: string;
  /** text of the confirm button, e.g. 'COMMON.DELETE' */
  confirmKey: string;
  /** red confirm button, for actions that delete something */
  danger?: boolean;
}

/**
 * Simple yes/cancel prompt in the new Roadwise design (card + page buttons), opened by ConfirmPromptService.
 * Closes with true on confirm; Cancel, Escape and a click outside close it with false.
 * It replaces the old FitConfirmDialog on the flow-2 pages; other pages still use the old one.
 */
@Component({
  selector: 'app-confirm-prompt',
  standalone: false,
  templateUrl: './confirm-prompt.component.html',
  styleUrls: ['../../../../../styles/portal.scss', './confirm-prompt.component.scss'],
})
export class ConfirmPromptComponent {
  protected readonly options = inject<ConfirmPromptOptions>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ConfirmPromptComponent, boolean>>(MatDialogRef);

  close(confirmed: boolean): void {
    this.dialogRef.close(confirmed);
  }
}
