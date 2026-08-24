                   POST /api/auth/login
                            │
                            ▼
                   ┌─────────────────┐
                   │  AuthService    │
                   └────────┬────────┘
                            │
                     Find user by email
                            │
                            ▼
                   ┌─────────────────┐
                   │ PasswordHasher  │
                   └────────┬────────┘
                            │
                         Verify
                            │
                    ┌───────┴───────┐
                    │               │
                  FAIL            SUCCESS
                    │               │
                   401              ▼
                         ┌─────────────────┐
                         │  TokenService   │
                         └────────┬────────┘
                                  │
                         Generate JWT
                                  │
                                  ▼
                             LoginResponse


# login flow
POST /api/auth/login
        │
        ▼
  Validate request
        │
        ▼
 Find user by email
        │
        ├── Not found ──→ 401
        │
        ▼
 Check account status
        │
        ├── Disabled ──→ 401/403
        │
        ▼
 Verify password
        │
        ├── Invalid ──→ 401
        │
        ▼
 Generate Access JWT
        │
        ▼
 Return LoginResponse                             