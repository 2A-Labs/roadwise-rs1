// payload kako dolazi iz JWT-a
export interface JwtPayloadDto {
  sub: string;
  email: string;
  is_admin: string;
  is_instructor: string;
  is_candidate: string;
  ver: string;
  iat: number;
  exp: number;
  aud: string;
  iss: string;
}
