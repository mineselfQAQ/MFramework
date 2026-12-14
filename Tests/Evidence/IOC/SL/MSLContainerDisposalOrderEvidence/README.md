# SL 单例释放顺序复现证据

仓库中的日志和 NUnit XML 为 Unity Test Runner 自动生成的脱敏副本。本机路径、用户名、机器名、IP、授权会话标识和环境专属服务地址以 `REDACTED_*` 占位，保留测试断言、失败信息、释放记录和退出状态。

检测阶段：问题寻找（Problem Finding）

## 执行环境

- Unity：`6000.0.61f1`
- Unity Test Framework：`1.6.0`
- 测试平台：`EditMode`
- 测试数量：`1`
- 结果：`1 Failed`
- Unity 进程退出码：`2`

原始文件：

- [NUnit XML 结果](./test-results.xml)
- [Unity 脱敏日志](./unity-test.log)

## 复现步骤

测试注册顺序为 B、A：

```csharp
container.RegisterSingleton<Dependency>(() => new Dependency(events));
container.RegisterSingleton<Consumer>(() =>
{
    var dependency = container.Resolve<Dependency>();
    consumer = new Consumer(dependency, events);
    return consumer;
});

container.Resolve<Consumer>();
container.Dispose();
```

A 持有 B，并在 `Dispose()` 时检查 B 是否已经被释放。测试期望 A 先释放、B 后释放：

```text
B.Create -> A.Create -> A.Dispose(BDisposed=False) -> B.Dispose
```

## 实际结果

Unity 日志摘录：

```text
释放记录：B.Create -> A.Create -> B.Dispose -> A.Dispose(BDisposed=True)
Test run completed. Exiting with code 2 (Failed). One or more tests failed.
```

NUnit 断言原文：

```text
Expected: False
But was:  True
```

## 结论

修复前的 `MSLContainer.Dispose()` 实现直接遍历 `_factoryDic.Values`。在本复现中，依赖 B 在持有它的 A 之前被释放，A 释放时观察到 `BDisposed=True`，因此该 SL 释放顺序缺陷已被实际测试复现。修复后的逆序释放逻辑位于 [MSLContainer.cs](../../../../../Assets/MFramework/Core/IOC/ServiceLocator/MSLContainer.cs#L77)。

## 解决处理方案（修复后追加）

保留 `_factoryDic` 负责按类型查询注册项，新增单例实际创建顺序列表。每个 `Factory<T>` 使用 `_tracked` 布尔值保证自身只加入一次；容器释放时逆序遍历该列表。这样 A 的工厂解析并创建 B 时，记录顺序为 B、A，释放顺序为 A、B。

本问题没有新增 `Assets/Tests` 正式模块测试；问题寻找阶段的测试源代码仍作为修复前快照保留在本目录，修复验证用的测试快照保存在 [AfterFix/MSLContainerDisposalOrderTests.cs](./AfterFix/MSLContainerDisposalOrderTests.cs)。

## 修复后验证

- Unity：`6000.0.61f1`
- Unity Test Framework：`1.6.0`
- 测试平台：`EditMode`
- 测试数量：`2`
- 结果：`2 Passed`
- Unity 进程退出码：`0`

修复后原始文件：

- [修复后 NUnit XML 结果](./AfterFix/test-results.xml)
- [修复后 Unity 脱敏日志](./AfterFix/unity-test.log)

修复后日志记录：

```text
释放记录：B.Create -> A.Create -> A.Dispose(BDisposed=False) -> B.Dispose
Test run completed. Exiting with code 0 (Ok). Run completed.
```

## 第二阶段：惰性解析下的依赖图与显式晚绑定依赖

原有的逆创建顺序可以覆盖“工厂创建期间解析依赖”的常规路径，但无法表达以下正常的 Service Locator 使用场景：

```text
先 Resolve<B>()，再 Resolve<A>()；A 的工厂再次 Resolve<B>() 并复用已缓存的单例 B
```

因此 `MSLContainer` 增加了两类生命周期依赖记录：

1. 工厂创建期间的嵌套 `Resolve` 自动记录依赖边，例如 `A -> B`。
2. 实例创建完成后才解析并长期持有的依赖，通过 `RegisterDependency<A, B>()` 显式声明。

容器只将容器拥有的单例工厂纳入依赖图；`RegisterFactory` 和调用方拥有的实例不参与容器释放。释放时以依赖关系为硬约束，对无依赖节点继续使用逆创建顺序作为稳定次序；循环依赖在解析或声明时直接抛出异常。

第二阶段验证源代码、脱敏后的 Unity Test Runner 结果和日志位于 [AfterFix/DependencyGraph](./AfterFix/DependencyGraph/)：

- [测试源代码](./AfterFix/DependencyGraph/MSLContainerDependencyGraphTests.cs)
- [NUnit XML 结果](./AfterFix/DependencyGraph/test-results.xml)
- [Unity 脱敏日志](./AfterFix/DependencyGraph/unity-test.log)

验证覆盖：

- 先解析 B、再解析 A 时复用同一个单例，并按 `A -> B` 释放；
- A -> B -> C 的嵌套依赖链；
- 创建完成后的晚绑定依赖通过 `RegisterDependency<LateConsumer, Dependency>()` 保证释放顺序；
- 工厂循环依赖被拒绝。

验证环境：Unity `6000.0.61f1`、Unity Test Framework `1.6.0`、EditMode，`4 Passed`，Unity 进程退出码 `0`。
