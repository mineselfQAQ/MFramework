using System;
using System.Collections.Generic;

using MFramework.Core.CoreEx;

namespace MFramework.Core
{
    /// <summary>
    /// 管理模块安装、运行时服务注册与对应的逆序清理。
    /// </summary>
    public sealed class ModuleHost : IFrameworkLifecycle
    {
        private readonly MFrameworkCore _core;
        private readonly IModule[] _modules;
        private readonly List<IModuleInstaller> _installedInstallers = new();
        private readonly List<IRuntimeService> _registeredRuntimeServices = new();
        private readonly HashSet<Type> _installedModuleTypes = new();

        public ModuleHost(MFrameworkCore core, IModule[] modules)
        {
            _core = core ?? throw new ArgumentNullException(nameof(core));
            _modules = modules ?? Array.Empty<IModule>();
        }

        public void Bootstrap()
        {
            try
            {
                InstallModules(_modules);
            }
            catch (Exception exception)
            {
                var cleanupExceptions = new List<Exception>();
                Cleanup(cleanupExceptions);

                if (cleanupExceptions.Count == 0) throw;

                cleanupExceptions.Insert(0, exception);
                throw new AggregateException("模块启动失败，且清理过程中发生错误", cleanupExceptions);
            }
        }

        public void Shutdown()
        {
            var cleanupExceptions = new List<Exception>();
            Cleanup(cleanupExceptions);

            if (cleanupExceptions.Count > 0)
            {
                throw new AggregateException("模块关闭失败", cleanupExceptions);
            }
        }

        private void InstallModules(IModule[] modules)
        {
            foreach (var module in modules)
            {
                InstallModule(module);
            }
        }

        private void InstallModule(IModule module)
        {
            if (module == null) return;

            var moduleType = module.GetType();
            if (!_installedModuleTypes.Add(moduleType)) return;

            InstallModules(module.ConfigureDependencies() ?? Array.Empty<IModule>());
            Install(module.ConfigureInstallers() ?? Array.Empty<IModuleInstaller>());
            RegisterRuntimeServices(module.ConfigureRuntimeServices() ?? Array.Empty<IRuntimeService>());
        }

        private void Install(IModuleInstaller[] installers)
        {
            foreach (var installer in installers)
            {
                if (installer == null) continue;

                // Install失败后仍需要尝试Uninstall，因此先记录所有权。
                _installedInstallers.Add(installer);
                installer.Install(_core);
            }
        }

        private void RegisterRuntimeServices(IRuntimeService[] runtimeServices)
        {
            foreach (var runtimeService in runtimeServices)
            {
                if (runtimeService == null) continue;

                if (_core.Register(runtimeService))
                {
                    _registeredRuntimeServices.Add(runtimeService);
                }
            }
        }

        private void Cleanup(List<Exception> cleanupExceptions)
        {
            for (int i = _registeredRuntimeServices.Count - 1; i >= 0; i--)
            {
                try
                {
                    _core.Unregister(_registeredRuntimeServices[i]);
                }
                catch (Exception exception)
                {
                    cleanupExceptions.Add(exception);
                }
            }

            _registeredRuntimeServices.Clear();

            for (int i = _installedInstallers.Count - 1; i >= 0; i--)
            {
                try
                {
                    _installedInstallers[i].Uninstall(_core);
                }
                catch (Exception exception)
                {
                    cleanupExceptions.Add(exception);
                }
            }

            _installedInstallers.Clear();
            _installedModuleTypes.Clear();
        }
    }
}
