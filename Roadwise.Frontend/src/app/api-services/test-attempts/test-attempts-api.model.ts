/** Same numbers as TestAttemptStatus.cs (the backend sends it as a number). */
export enum TestAttemptStatus {
  InProgress = 0,
  Submitted = 1,
  /** closed because the candidate started another test */
  Abandoned = 2
}

// === COMMANDS (WRITE) ===

/**
 * Body for POST /TestAttempts
 * Corresponds to: StartTestAttemptCommand.cs
 */
export interface StartTestAttemptCommand {
  theoryTestId: number;
}

/**
 * Body for PUT /TestAttempts/{id}/Questions/{questionId}
 * Corresponds to: SaveAttemptAnswerCommand.cs (the ids come from the route)
 */
export interface SaveAttemptAnswerCommand {
  /** the whole selection for the question; an empty list clears it */
  answerIds: number[];
}

// === QUERIES (READ) ===

/**
 * Response for GET /TestAttempts/{id}
 * Corresponds to: GetTestAttemptByIdQueryDto.cs
 */
export interface GetTestAttemptByIdQueryDto {
  id: number;
  theoryTestId: number;
  theoryTestTitle: string;
  status: TestAttemptStatus;
  startedAtUtc: string;
  questions: AttemptQuestionDto[];
}

export interface AttemptQuestionDto {
  id: number;
  text: string;
  /** relative URL, shown with the apiUrl pipe */
  imagePath: string | null;
  /** area of the question (its category) */
  questionCategoryName: string;
  points: number;
  orderNumber: number;
  answers: AttemptAnswerDto[];
  /** answers the candidate already saved for this question */
  selectedAnswerIds: number[];
}

/** No isCorrect on purpose: the candidate must not see the solution. */
export interface AttemptAnswerDto {
  id: number;
  text: string;
  orderNumber: number;
}
