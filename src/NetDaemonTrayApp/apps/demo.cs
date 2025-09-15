using Microsoft.Extensions.Logging;
using NetDaemon.AppModel;
using NetDaemon.HassModel;
using NetDaemonTrayApp.Services;

[NetDaemonApp]
public class DemoApp
{
	public DemoApp(IHaContext ha, ILogger<DemoApp> logger, ITrayNotifier tray)
	{
		logger.LogInformation("DemoApp started");
		tray.Show("NetDaemon", "DemoApp started", NotificationLevel.Info);

		ha.Entity("input_button.test_button")
			.StateAllChanges()
			.Subscribe(_ =>
			{
				logger.LogInformation("Button pressed");
				tray.Show("DemoApp", "Button pressed", NotificationLevel.Info);
				ha.Entity("input_boolean.test_bool").CallService("toggle");
			});
	}
}
