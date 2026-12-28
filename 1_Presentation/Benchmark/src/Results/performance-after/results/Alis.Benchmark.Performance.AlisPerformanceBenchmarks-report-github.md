```

BenchmarkDotNet v0.14.0, macOS 27.3 (26C62) [Darwin 27.3.0]
Apple M3 Max, 1 CPU, 16 logical and 16 physical cores
.NET SDK 10.0.203
  [Host] : .NET 8.0.27 (8.0.2726.22922), Arm64 RyuJIT AdvSIMD

Job=Short  Runtime=.NET 8.0  Force=True  
Server=True  Toolchain=InProcessEmitToolchain  IterationCount=3  
LaunchCount=1  WarmupCount=3  

```
| Method                           | Mean         | Error       | StdDev    | Gen0    | Gen1    | Gen2    | Allocated |
|--------------------------------- |-------------:|------------:|----------:|--------:|--------:|--------:|----------:|
| Ecs_Query_Inline_OneComponent    |     582.6 ns |    10.74 ns |   0.59 ns |       - |       - |       - |         - |
| Ecs_Query_Delegate_TwoComponents |   2,740.0 ns |   115.05 ns |   6.31 ns |       - |       - |       - |         - |
| Ecs_AddRemove_OneComponent       |  30,367.8 ns | 4,394.17 ns | 240.86 ns |       - |       - |       - |         - |
| Ecs_AddRemove_FourComponents     |  49,293.6 ns | 2,318.11 ns | 127.06 ns |       - |       - |       - |         - |
| Ecs_CreateAndDisposeScene_2048   |  22,675.3 ns | 1,533.22 ns |  84.04 ns |  9.6741 |  1.3733 |       - |   81192 B |
| Particle_Emit_1024               |  26,828.9 ns | 1,959.71 ns | 107.42 ns |       - |       - |       - |         - |
| Particle_Update_2048             |  90,990.2 ns | 1,478.85 ns |  81.06 ns |       - |       - |       - |         - |
| Particle_EmitAndUpdate_Frame     |  32,512.3 ns |   317.83 ns |  17.42 ns |       - |       - |       - |         - |
| Ui_BuildVertexData_TextHeavy     | 110,313.1 ns | 4,024.08 ns | 220.57 ns | 33.6914 | 31.4941 | 31.4941 |  571463 B |
| Ui_Batch_QueueAndTransform       |     693.7 ns |   201.56 ns |  11.05 ns |       - |       - |       - |         - |
| BitmapFont_MeasureWidth          |  28,073.1 ns |   438.23 ns |  24.02 ns |       - |       - |       - |         - |
