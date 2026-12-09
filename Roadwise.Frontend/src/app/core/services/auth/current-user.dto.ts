export interface CurrentUserDto {
  userId: number;
  email: string;
  isAdmin: boolean;
  isInstructor: boolean;
  isCandidate: boolean;
  tokenVersion: number;
}
