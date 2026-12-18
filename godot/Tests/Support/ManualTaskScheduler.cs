using System.Collections.Generic;
using System.Threading.Tasks;

namespace G3MM4.Tests.Support
{
    /// <summary>Runs queued tasks only when <see cref="RunAll"/> is called, on the calling thread.</summary>
    public sealed class ManualTaskScheduler : TaskScheduler
    {
        private readonly Queue<Task> _queue = new();

        public int Pending => _queue.Count;

        public void RunAll()
        {
            while (_queue.Count > 0) TryExecuteTask(_queue.Dequeue());
        }

        protected override void QueueTask(Task task) => _queue.Enqueue(task);

        protected override bool TryExecuteTaskInline(Task task, bool previouslyQueued) => false;

        protected override IEnumerable<Task> GetScheduledTasks() => _queue;
    }
}
