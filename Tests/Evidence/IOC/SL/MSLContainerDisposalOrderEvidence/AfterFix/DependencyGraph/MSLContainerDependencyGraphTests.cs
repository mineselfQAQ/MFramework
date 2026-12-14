using System;
using System.Collections.Generic;

using MFramework.Core;
using MFramework.Core.IOC;

using NUnit.Framework;

namespace MFramework.Tests.ServiceLocator
{
    [TestFixture]
    public sealed class MSLContainerDependencyGraphTests
    {
        [Test]
        public void Dispose_UsesDependencyGraph_WhenDependencyWasResolvedFirst()
        {
            var events = new List<string>();
            var container = new MSLContainer();
            Consumer consumer = null;

            container.RegisterSingleton<Dependency>(() => new Dependency(events));
            container.RegisterSingleton<Consumer>(() =>
            {
                Dependency dependency = container.Resolve<Dependency>();
                consumer = new Consumer(dependency, events);
                return consumer;
            });

            Dependency dependencyFirst = container.Resolve<Dependency>();
            Consumer consumerResolved = container.Resolve<Consumer>();

            Assert.That(consumerResolved.Dependency, Is.SameAs(dependencyFirst));

            container.Dispose();

            Assert.That(consumer.DependencyWasDisposedWhenConsumerDisposed, Is.False);
            Assert.That(events, Is.EqualTo(new[]
            {
                "B.Create",
                "A.Create",
                "A.Dispose(BDisposed=False)",
                "B.Dispose",
            }));
        }

        [Test]
        public void Dispose_UsesDependencyGraph_ForNestedChain()
        {
            var events = new List<string>();
            var container = new MSLContainer();

            container.RegisterSingleton<Leaf>(() => new Leaf(events));
            container.RegisterSingleton<Middle>(() => new Middle(container.Resolve<Leaf>(), events));
            container.RegisterSingleton<Root>(() => new Root(container.Resolve<Middle>(), events));

            container.Resolve<Leaf>();
            container.Resolve<Root>();
            container.Dispose();

            Assert.That(events, Is.EqualTo(new[]
            {
                "C.Create",
                "B.Create",
                "A.Create",
                "A.Dispose",
                "B.Dispose",
                "C.Dispose",
            }));
        }

        [Test]
        public void Dispose_UsesExplicitDependency_ForLateResolve()
        {
            var events = new List<string>();
            var container = new MSLContainer();

            container.RegisterSingleton<LateConsumer>(() => new LateConsumer(events));
            container.RegisterSingleton<Dependency>(() => new Dependency(events));
            container.RegisterDependency<LateConsumer, Dependency>();

            LateConsumer consumer = container.Resolve<LateConsumer>();
            consumer.SetDependency(container.Resolve<Dependency>());
            container.Dispose();

            Assert.That(events, Is.EqualTo(new[]
            {
                "A.Create",
                "B.Create",
                "A.Dispose(BDisposed=False)",
                "B.Dispose",
            }));
        }

        [Test]
        public void Resolve_RejectsCircularFactoryDependency()
        {
            var container = new MSLContainer();
            container.RegisterSingleton<First>(() => new First(container.Resolve<Second>()));
            container.RegisterSingleton<Second>(() => new Second(container.Resolve<First>()));

            UnityFrameworkException exception = Assert.Throws<UnityFrameworkException>(() => container.Resolve<First>());

            Assert.That(exception.Message, Does.Contain("循环依赖"));
            container.Dispose();
        }

        private sealed class Dependency : IDisposable
        {
            private readonly List<string> _events;

            public bool IsDisposed { get; private set; }

            public Dependency(List<string> events)
            {
                _events = events;
                _events.Add("B.Create");
            }

            public void Dispose()
            {
                IsDisposed = true;
                _events.Add("B.Dispose");
            }
        }

        private sealed class Consumer : IDisposable
        {
            private readonly Dependency _dependency;
            private readonly List<string> _events;

            public Dependency Dependency => _dependency;
            public bool DependencyWasDisposedWhenConsumerDisposed { get; private set; }

            public Consumer(Dependency dependency, List<string> events)
            {
                _dependency = dependency;
                _events = events;
                _events.Add("A.Create");
            }

            public void Dispose()
            {
                DependencyWasDisposedWhenConsumerDisposed = _dependency.IsDisposed;
                _events.Add($"A.Dispose(BDisposed={DependencyWasDisposedWhenConsumerDisposed})");
            }
        }

        private sealed class LateConsumer : IDisposable
        {
            private readonly List<string> _events;
            private Dependency _dependency;

            public LateConsumer(List<string> events)
            {
                _events = events;
                _events.Add("A.Create");
            }

            public void SetDependency(Dependency dependency)
            {
                _dependency = dependency;
            }

            public void Dispose()
            {
                _events.Add($"A.Dispose(BDisposed={_dependency.IsDisposed})");
            }
        }

        private sealed class Leaf : IDisposable
        {
            private readonly List<string> _events;

            public Leaf(List<string> events)
            {
                _events = events;
                _events.Add("C.Create");
            }

            public void Dispose() => _events.Add("C.Dispose");
        }

        private sealed class Middle : IDisposable
        {
            private readonly List<string> _events;

            public Middle(Leaf leaf, List<string> events)
            {
                _events = events;
                _events.Add("B.Create");
            }

            public void Dispose() => _events.Add("B.Dispose");
        }

        private sealed class Root : IDisposable
        {
            private readonly List<string> _events;

            public Root(Middle middle, List<string> events)
            {
                _events = events;
                _events.Add("A.Create");
            }

            public void Dispose() => _events.Add("A.Dispose");
        }

        private sealed class First
        {
            public First(Second second)
            {
            }
        }

        private sealed class Second
        {
            public Second(First first)
            {
            }
        }
    }
}
