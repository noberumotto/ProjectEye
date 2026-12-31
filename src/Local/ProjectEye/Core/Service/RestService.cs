using System;
using System.Windows.Threading;

namespace ProjectEye.Core.Service
{
    public class RestService : IService
    {
        /// <summary>
        /// 计时器
        /// </summary>
        private readonly DispatcherTimer timer;

        private int timed = 0;
        private Views.SnoozeBall ball;
        private readonly StatisticService statistic;
        private readonly SoundService sound;
        public bool IsResting => timer.IsEnabled;
        public bool IsResuming { get; private set; }
        public event Action Snoozed;

        public void Snooze()
        {
            if (main.IsSnoozing || IsResuming || !config.options.Behavior.AllowSnooze) return;
            main.IsSnoozing = true;
            main.StopBusyListener();
            timer.Stop();
            Snoozed?.Invoke();
            // Hide immediately so a fast click cannot race the closing animation.
            foreach (var window in WindowManager.GetWindows("TipWindow")) window.Hide();
            ball = new Views.SnoozeBall(config.options.Behavior.SnoozeMinutes, Resume);
            ball.Show();
        }

        private void CancelSnooze()
        {
            if (!main.IsSnoozing) return;
            main.IsSnoozing = false;
            ball.Dismiss();
            ball = null;
        }

        private void Resume()
        {
            if (!main.IsSnoozing) return;
            CancelSnooze();
            IsResuming = true;
            WindowManager.Show("TipWindow");
            Start();
        }

        /// <summary>
        /// 倒计时更改时发生
        /// </summary>
        public event RestEventHandler TimeChanged;
        /// <summary>
        /// 休息结束时发生
        /// </summary>
        public event RestEventHandler RestCompleted;
        /// <summary>
        /// 进入休息状态时发生
        /// </summary>
        public event RestEventHandler RestStart;
        private readonly ConfigService config;
        private readonly MainService main;
        public RestService(
            ConfigService config,
            MainService main,
            StatisticService statistic,
            SoundService sound)
        {
            this.config = config;
            this.main = main;
            this.statistic = statistic;
            this.sound = sound;
            main.OnPause += (s, e) => CancelSnooze();
            System.Windows.Application.Current.Exit += (s, e) => CancelSnooze();
            //初始化计时器
            timer = new DispatcherTimer();
            timer.Tick += new EventHandler(timer_Tick);
            timer.Interval = new TimeSpan(0, 0, 1);

        }



        public void Init()
        {
        }
        /// <summary>
        /// 开始休息
        /// </summary>
        public void Start()
        {
            if (IsResting || main.IsSnoozing) return;
            main.StopBusyListener();
            timed = config.options.General.RestTime;
            timer.Start();
            RestStart?.Invoke(this, timed);
        }
        /// <summary>
        /// 休息结束
        /// </summary>
        private void End()
        {
            IsResuming = false;
            if (config.options.General.Data)
                statistic.Add(StatisticType.ResetTime, config.options.General.RestTime);
            WindowManager.Hide("TipWindow");
            timer.Stop();
            timed = config.options.General.RestTime;
            main.ReStartWorkTimerWatch();
            OnResetCompleted();
            if (config.options.General.Sound) sound.Play();
            main.ReStart();

        }
        private void timer_Tick(object sender, EventArgs e)
        {
            if (timed <= 1)
            {
                End();
            }
            else
            {
                timed--;
                OnTimeChanged();
            }
        }
        private void OnTimeChanged()
        {
            TimeChanged?.Invoke(this, timed);
        }
        private void OnResetCompleted()
        {
            RestCompleted?.Invoke(this, 0);
        }


    }
}
