# Engineering Rules

1. Follow SOLID principles in all implementations.
2. Use modular code design and keep components loosely coupled.
3. Segregate code across clear layers: `Models`, `Repositories`, `Services`, `Controllers`.
4. Keep business logic only in the correct layer.
5. Do not mix infrastructure, UI, and domain logic in the same class.
6. Each file/class must have a single responsibility.
7. Follow dependency injection consistently for all dependencies.
8. Follow interface segregation: small, focused interfaces only.
9. Define interfaces first, then provide concrete implementations.
10. Depend on abstractions, not concrete classes.
11. Keep controllers thin: orchestrate requests/responses only.
12. Keep repositories focused on data access only.
13. Keep services focused on application/business behavior only.
14. Models should represent data contracts/domain entities only.
15. Avoid static/global state for business workflows unless strictly required.
16. Write code that is testable by design (mockable interfaces and isolated units).
17. Use clear naming and folder structure that reflects the layered architecture.
