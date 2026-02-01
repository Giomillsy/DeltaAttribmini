
# TODO.md

## What to read / understand next (so I can implement the flow cleanly)

- **gRPC server-streaming in .NET (client side + server side)**
  - How `AsyncServerStreamingCall<T>` works
  - `ResponseStream.MoveNext(...)` vs `ResponseStream.ReadAllAsync(...)`
  - What “stream ends” means and how errors surface (`RpcException`)

- **async/await mental model in C#**
  - What `async` changes about a method (it becomes a state machine)
  - What `await` does (yields, doesn’t block a thread)
  - Why avoiding `.Result` / `.Wait()` matters (thread-pool starvation / deadlocks)

- **Cancellation + timeouts**
  - How to use `ServerCallContext.CancellationToken` (server side)
  - How to pass `CancellationToken` into gRPC calls (client side)
  - How to set deadlines/timeouts for gRPC requests (basic concept)

- **Materializing async streams so LINQ can be used**
  - Converting a server-stream of rows into `List<Row>` (accumulate pattern)
  - What LINQ operates on (`IEnumerable<T>`) and why you usually collect first
  - When streaming processing is better than collecting (memory vs simplicity)

- **Dependency Injection in ASP.NET Core (basic usage only)**
  - How `AddGrpcClient<TClient>(...)` works
  - How to resolve a client via constructor injection in a service class
  - What “scoped” vs “singleton” means (just enough to not shoot yourself)

- **C# collections + LINQ basics (for attribution-style transforms)**
  - `List<T>` vs arrays; `Count`, indexing
  - Core LINQ operators you’ll actually use: `Where`, `Select`, `GroupBy`, `Sum`, `OrderBy`
  - Tuple/record basics for shaping intermediate results

