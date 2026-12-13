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
  theoryTestTitle: string;
  /** seconds left when the server answered (null = no time limit); the page counts down from it */
  secondsLeft: number | null;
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
  /** already in order */
  answers: AttemptAnswerDto[];
  /** answers the candidate already saved for this question */
  selectedAnswerIds: number[];
}

/** No isCorrect on purpose: the candidate must not see the solution. */
export interface AttemptAnswerDto {
  id: number;
  text: string;
}
