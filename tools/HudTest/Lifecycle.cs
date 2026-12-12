// Exercise the real control handlers without networking or the application singleton.
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
namespace Tera.Game { enum PlayerClass { Valkyrie } }
namespace DamageMeter.UI.HUD.Controls
{
    internal sealed class PacketProcessor
    {
        public static PacketProcessor Instance { get; } = new PacketProcessor();
        public PacketProcessor EntityTracker => null;
        public PacketProcessor MeterUser => null;
        public PacketProcessor RaceGenderClass => null;
        public Tera.Game.PlayerClass Class => default;
    }

    internal sealed class Boss
    {
        public event PropertyChangedEventHandler PropertyChanged;
        public int Subscribers => PropertyChanged?.GetInvocationList().Length ?? 0;
        public long MaxHP => 100;
        public long CurrentHP => 75;
        public bool Enraged { get; private set; }
        public Visibility Visible => Visibility.Visible;
        public void SetEnrage(bool active)
        {
            Enraged = active;
            PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(nameof(Enraged)));
        }
    }

    public partial class BossGage : UserControl
    {
        private readonly Grid RunemarksGrid = new Grid();
        private readonly Grid HPgauge = new Grid { Width = 400 };
        private readonly Grid NextEnrage = new Grid();
        private void InitializeComponent() { }

        [STAThread]
        public static void Main()
        {
            var boss = new Boss();
            var view = new BossGage { DataContext = boss };
            for (int i=0;i<1000;i++)
            {
                view.UserControl_Loaded(view,null);
                if (boss.Subscribers!=1) throw new Exception("Duplicate subscription");
                boss.SetEnrage(true);
                if (i%2==0) boss.SetEnrage(false);
                var oldTimer = view._enrageTimer;
                if (oldTimer != null) view.OnCountdown(oldTimer,null);
                var remaining = view.CurrentEnrageTime;
                view.UserControl_Unloaded(view,null);
                if (view._enrageTimer != null) throw new Exception("Active timer");
                if (boss.Subscribers!=0) throw new Exception("Subscription survived unload");
                boss.SetEnrage(false);
                view.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
                if (view.CurrentEnrageTime!=remaining) throw new Exception("Stale tick");
            }
            Console.WriteLine("1000 load/unload cycles passed");
        }
    }
}
