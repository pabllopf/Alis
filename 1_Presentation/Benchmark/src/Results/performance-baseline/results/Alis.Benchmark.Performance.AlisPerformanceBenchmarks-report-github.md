```

BenchmarkDotNet v0.14.0, macOS 27.3 (26C62) [Darwin 27.3.0]
Apple M3 Max, 1 CPU, 16 logical and 16 physical cores
.NET SDK 10.0.203
  [Host] : .NET 8.0.27 (8.0.2726.22922), Arm64 RyuJIT AdvSIMD

Job=Short  Runtime=.NET 8.0  Force=True  
Server=True  Toolchain=InProcessEmitToolchain  IterationCount=3  
LaunchCount=1  WarmupCount=3  

```
| Method                           | Mean         | Error        | StdDev      | Gen0    | Gen1    | Gen2    | Allocated |
|--------------------------------- |-------------:|-------------:|------------:|--------:|--------:|--------:|----------:|
| Ecs_Query_Inline_OneComponent    |     585.1 ns |     27.38 ns |     1.50 ns |       - |       - |       - |         - |
| Ecs_Query_Delegate_TwoComponents |   2,731.8 ns |     22.60 ns |     1.24 ns |       - |       - |       - |         - |
| Ecs_AddRemove_OneComponent       |  35,067.8 ns |  3,329.00 ns |   182.47 ns |       - |       - |       - |         - |
| Ecs_AddRemove_FourComponents     |  54,098.2 ns |  4,490.73 ns |   246.15 ns |       - |       - |       - |         - |
| Ecs_CreateAndDisposeScene_2048   |  22,731.1 ns |  1,631.70 ns |    89.44 ns |  9.6741 |  1.1902 |       - |   81160 B |
| Particle_Emit_1024               |  27,589.4 ns |    223.30 ns |    12.24 ns |       - |       - |       - |         - |
| Particle_Update_2048             | 136,563.5 ns |  2,857.23 ns |   156.61 ns |       - |       - |       - |         - |
| Particle_EmitAndUpdate_Frame     |  36,107.0 ns |  4,743.46 ns |   260.00 ns |       - |       - |       - |         - |
| Ui_BuildVertexData_TextHeavy     | 116,149.3 ns | 26,881.92 ns | 1,473.49 ns | 35.8887 | 33.6914 | 33.6914 |  571465 B |
| Ui_Batch_QueueAndTransform       |     795.7 ns |     28.72 ns |     1.57 ns |       - |       - |       - |         - |
| BitmapFont_MeasureWidth          |  28,080.8 ns |  2,908.05 ns |   159.40 ns |       - |       - |       - |         - |
