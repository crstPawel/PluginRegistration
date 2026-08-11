using System;
using System.Runtime.CompilerServices;

// Public key of PluginRegistration.Core (PluginRegistration.Core.snk) — required when Attributes is strong-named.
[assembly: InternalsVisibleTo("PluginRegistration.Core, PublicKey=002400000480000094000000060200000024000052534131000400000100010045754ddf996868cd949e223cfc21a15b3196b1694fd3e3261d0f65a6169bdb304da722e5ca4fd914fd6805d1b817a2f3068c6b6f085b50c8901c8380d597c87f7d0bbb0989774f5734a5d04f798f1d15c751de3f3b803b893778c152d785077b6f43a48574107352a20787010a00321af8f8c2a388fab2bf453795f5f5909bb7")]

namespace PluginRegistration.Attributes
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = true)]
    public sealed class PluginRegistrationAttribute : Attribute
    {
        public PluginRegistrationAttribute(
            MessageTypeEnum message,
            string entityLogicalName,
            StageEnum stage,
            ExecutionModeEnum executionMode,
            string[] filteringAttributes,
            int executionOrder)
        {
            Message = message.ToString();
            EntityLogicalName = entityLogicalName;
            Stage = stage;
            ExecutionMode = executionMode;
            FilteringAttributes = filteringAttributes;
            ExecutionOrder = executionOrder;
        }

       internal static PluginRegistrationAttribute CreateStep(
            MessageTypeEnum message,
            string entityLogicalName,
            StageEnum stage,
            ExecutionModeEnum executionMode,
            string[] filteringAttributes,
            int executionOrder)
        {
            return new PluginRegistrationAttribute(
                message,
                entityLogicalName,
                stage,
                executionMode,
                filteringAttributes,
                executionOrder);
        }

        public string? Id { get; set; }
        public string? Message { get; }
        
        
        
        
        public bool DeleteAsyncOperation { get; set; }

        public bool Server { get; set; } = true;
        
        public PluginStepOperationEnum? Action { get; set; }

        /// <summary>
        /// Isolation mode for the plugin assembly.
        /// Default is Sandbox. Use None only if your environment explicitly allows full-trust registration.
        /// </summary>
        public IsolationModeEnum IsolationMode { get; set; } = IsolationModeEnum.Sandbox;

        public string? EntityLogicalName { get; }
        public string[] FilteringAttributes { get; }
        public string? Name { get; set; }
        public int ExecutionOrder { get; }
        public StageEnum? Stage { get; }
        public ExecutionModeEnum ExecutionMode { get; }
    }
}