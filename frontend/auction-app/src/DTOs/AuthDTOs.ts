export interface RegisterUserDto {
  username: string;
  password: string;
  confirmPassword: string;
}

export interface LoginUserDto {
  username: string;
  password: string;
}

export interface LoginResultDto {
  username: string;
  token: string;
}
