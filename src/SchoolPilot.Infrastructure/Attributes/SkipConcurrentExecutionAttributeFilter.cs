

using Hangfire;
using Hangfire.Common;
using Hangfire.Server;
using NLog;
using SchoolPilot.Data.Entities;
using SchoolPilot.Infrastructure.Commands.Users;
using System.Reflection;

namespace SchoolPilot.Infrastructure.Attributes
{
    //This lock setup was originally taken from https://discuss.hangfire.io/t/job-reentrancy-avoidance-proposal/607
    public class SkipConcurrentExecutionAttributeFilter : IServerFilter
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private const int TimeoutInSeconds = 100;

        public void OnPerforming(PerformingContext filterContext)
        {
            var skipConcurrentActivationFilter = filterContext.BackgroundJob.Job.Method.GetCustomAttribute<SkipConcurrentFilterAttribute>();
            if (skipConcurrentActivationFilter == null)
            {
                return;
            }

            var resourceKey = skipConcurrentActivationFilter.GetResourceKey(filterContext.BackgroundJob.Job);

            var timeout = TimeSpan.FromSeconds(TimeoutInSeconds);

            filterContext.Items["Resource"] = resourceKey;

            try
            {
                Logger.Debug($"Attempting to get lock for resource key:{resourceKey}");

                var distributedLock = filterContext.Connection.AcquireDistributedLock(resourceKey, timeout);

                //RedisConnection returns if lock is already taken, leaving the lock as null
                if (distributedLock == null)
                {
                    Logger.Error($"Lock was taken for resource key:{resourceKey}");
                    CancelJob(filterContext, resourceKey);
                }
                filterContext.Items["DistributedLock"] = distributedLock;

                Logger.Debug($"Lock has been taken for resource key:{resourceKey}");
            }
            //MemoryConnection throws an exception if lock is taken, though it uses Monitor which is not thread safe, so it doesn't work right unless run with single thread
            catch (Exception e)
            {
                Logger.Error(e, $"Getting lock threw exception for resource key:{resourceKey};\n " + e.Message);
                CancelJob(filterContext, resourceKey);
            }
        }

        private static void CancelJob(PerformingContext filterContext, string resourceKey)
        {
            var jobId = filterContext.BackgroundJob.Id;
            Logger.Debug($"Cancelling the job:{jobId} for resource key:{resourceKey}");
            BackgroundJob.Delete(jobId);
            filterContext.Canceled = true;
        }

        public void OnPerformed(PerformedContext filterContext)
        {
            if (!filterContext.Items.ContainsKey("Resource") || filterContext.Canceled)
            {
                return;
            }

            if (!filterContext.Items.ContainsKey("DistributedLock"))
            {
                throw new InvalidOperationException("Can not release a distributed lock: it was not acquired.");
            }

            var resource = (string)filterContext.Items["Resource"];

            var distributedLock = (IDisposable)filterContext.Items["DistributedLock"];
            //distributedLock.Dispose();

            Logger.Debug($"Lock has been released for resource {resource}");

        }
    }

    public class SkipConcurrentUserActivationFilterAttribute : SkipConcurrentFilterAttribute
    {
        internal override string ResourceType => "UserActivation";

        internal override string GetResource(Job job)
        {
            return ((ActivatePendingUser.Command)job.Args[0]).UserId.ToString();
        }
    }

    public class SkipConcurrentUserActivationsFilterAttribute : SkipConcurrentFilterAttribute
    {
        internal override string ResourceType => "UserActivations";

        internal override string GetResource(Job job)
        {
            return ((ActivatePendingUsersAffiliations.Command)job.Args[0]).UserId.ToString();
        }
    }

    public class SkipConcurrentCopyUsersForTestingFilterAttribute : SkipConcurrentFilterAttribute
    {
        internal override string ResourceType => "CopyUsersTesting";

        internal override string GetResource(Job job)
        {
            return ((UserAffiliation)job.Args[1]).UserId.ToString();
        }
    }

    //public class SkipConcurrentRunScriptFilterAttribute : SkipConcurrentFilterAttribute
    //{
    //    internal override string ResourceType => "RunScript";

    //    internal override string GetResource(Job job)
    //    {
    //        var command = (RunScript.Command)job.Args[0];
    //        return $"{command.Type.GetDescription()}:{command.SubFolder}:{command.FileName}";
    //    }
    //}
    public class SkipConcurrentCcdaExtractionFilterAttribute : SkipConcurrentFilterAttribute
    {
        internal override string ResourceType => "CcdaExtraction";

        internal override string GetResource(Job job)
        {
            return ((Guid)job.Args[1]).ToString();
        }
    }


    public abstract class SkipConcurrentFilterAttribute : JobFilterAttribute
    {
        internal abstract string ResourceType { get; }
        internal abstract string GetResource(Job job);

        public string GetResourceKey(Job job)
        {
            return $"{ResourceType}:{GetResource(job)}";
        }
    }
}
