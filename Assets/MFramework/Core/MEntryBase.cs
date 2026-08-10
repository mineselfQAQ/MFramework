using System;

using MFramework.Core.CoreEx;
using MFramework.Core.Internal;
using MFramework.Core.Tracker;

using UnityEngine;

namespace MFramework.Core
{
    /// <summary>
    /// 框架的唯一入口，一个项目仅应该存在一个MEntry
    /// MEntry本质上是MFramework的一层封装，操作由MFramework提供
    /// </summary>
    [DisallowMultipleComponent]
    public abstract class MEntryBase : MonoBehaviour
    {
        protected MFrameworkCore Core { get; private set; }

        protected void Awake()
        {
            Core = CreateCore();
            // 事件注册
            Core.OnBootstrapping(OnBootstrapping);
            Core.OnBootstrapped(OnBootstrapped);
            Core.OnInitializing(OnInitializing);
            Core.OnInitialized(OnInitialized);
            Core.OnShuttingDown(OnShuttingDown);
            Core.OnShutdown(OnShutdown);
            // 流程项注册
            Core.AddLifecycle(new InternalLifecycle());
            Core.AddLifecycle(CreateModuleHost());

            var lifecycles = ConfigureLifecycles();
            if (lifecycles != null)
            {
                foreach (var lifecycle in lifecycles)
                {
                    Core.AddLifecycle(lifecycle);
                }
            }

            // 启动
            MLog.SetDefaultLogFilter(SetLogFilter());
            MLog.Bootstrap(); // 主动提前，使OnBootstrapping事件中可进行MLog操作
            Core.Bootstrap();
        }

        protected void Start()
        {
            Core.Initialize();
        }

        protected void FixedUpdate()
        {
            if (!CanDispatchUnityLifecycle()) return;

            Core.FixedUpdate();
            OnUnityFixedUpdate();
        }

        protected void Update()
        {
            if (!CanDispatchUnityLifecycle()) return;

            Core.Update();
            OnUnityUpdate();
        }

        protected void LateUpdate()
        {
            if (!CanDispatchUnityLifecycle()) return;

            Core.LateUpdate();
            OnUnityLateUpdate();
        }

        protected void OnApplicationFocus(bool hasFocus)
        {
            if (!CanDispatchUnityLifecycle()) return;

            Core.OnApplicationFocus(hasFocus);
            OnUnityApplicationFocus(hasFocus);
        }

        protected void OnApplicationPause(bool pauseStatus)
        {
            if (!CanDispatchUnityLifecycle()) return;

            Core.OnApplicationPause(pauseStatus);
            OnUnityApplicationPause(pauseStatus);
        }

        protected virtual void OnApplicationQuit()
        {
            try
            {
                Core?.Shutdown();
            }
            finally
            {
                if (Core != null)
                {
                    // 主动延后，使MTrackerLog正确输出。
                    MLog.Shutdown(Core);
                }
            }
        }

        protected virtual MFrameworkCore CreateCore()
        {
            return new MCore();
        }

        protected ModuleHost CreateModuleHost()
        {
            var modules = ConfigureModules();
            return new ModuleHost(Core, modules);
        }

        /// <summary>
        /// 添加Module/ServiceProvider
        /// </summary>
        /// <returns></returns>
        protected virtual IModule[] ConfigureModules()
        {
            return Array.Empty<IModule>();
        }

        /// <summary>
        /// 添加由同一对象成对负责启动与关闭的框架生命周期项。
        /// </summary>
        protected virtual IFrameworkLifecycle[] ConfigureLifecycles()
        {
            return Array.Empty<IFrameworkLifecycle>();
        }

        protected virtual void OnBootstrapping(TrackerStartedEvent e) { }
        protected virtual void OnBootstrapped(TrackerStoppedEvent e) { }
        protected virtual void OnInitializing(TrackerStartedEvent e) { }
        protected virtual void OnInitialized(TrackerStoppedEvent e) { }
        protected virtual void OnShuttingDown(TrackerStartedEvent e) { }
        protected virtual void OnShutdown(TrackerStoppedEvent e) { }

        protected virtual void OnUnityUpdate() { }
        protected virtual void OnUnityFixedUpdate() { }
        protected virtual void OnUnityLateUpdate() { }
        protected virtual void OnUnityApplicationFocus(bool hasFocus) { }
        protected virtual void OnUnityApplicationPause(bool pauseStatus) { }

        protected virtual MLog.LogFilter SetLogFilter()
        {
            return MLog.BUILD_FILTER;
        }

        private bool CanDispatchUnityLifecycle()
        {
            return Core != null && Core.State == CoreState.Running;
        }
    }
}
