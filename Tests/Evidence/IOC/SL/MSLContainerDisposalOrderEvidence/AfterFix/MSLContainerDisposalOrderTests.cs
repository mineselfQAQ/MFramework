using System;
using System.Collections.Generic;

using MFramework.Core.IOC;

using NUnit.Framework;

namespace MFramework.Tests.ServiceLocator
{
    [TestFixture]
    public sealed class MSLContainerDisposalOrderTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void Dispose_ReleasesDependentSingletonBeforeItsDependency(bool registerDependencyFirst)
        {
            var events = new List<string>();
            var container = new MSLContainer();
            Consumer consumer = null;

            void RegisterDependency()
            {
                container.RegisterSingleton<Dependency>(() => new Dependency(events));
            }

            void RegisterConsumer()
            {
                container.RegisterSingleton<Consumer>(() =>
                {
                    var dependency = container.Resolve<Dependency>();
                    consumer = new Consumer(dependency, events);
                    return consumer;
                });
            }

            if (registerDependencyFirst)
            {
                RegisterDependency();
                RegisterConsumer();
            }
            else
            {
                RegisterConsumer();
                RegisterDependency();
            }

            container.Resolve<Consumer>();
            container.Dispose();

            string actual = string.Join(" -> ", events);
            TestContext.Progress.WriteLine($"释放记录：{actual}");

            Assert.That(consumer.DependencyWasDisposedWhenConsumerDisposed, Is.False);
            Assert.That(
                events,
                Is.EqualTo(new[]
                {
                    "B.Create",
                    "A.Create",
                    "A.Dispose(BDisposed=False)",
                    "B.Dispose",
                }));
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
    }
}
