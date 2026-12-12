using ClassIsland.Core.Abstractions;
using ClassIsland.Core.Attributes;
using ClassIsland.Core.Extensions.Registry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace HWWCIP;

[PluginEntrance]
public sealed class Plugin : PluginBase
{
    public override void Initialize(HostBuilderContext context, IServiceCollection services)
    {
        var settings = new HwwcipSettingsService(PluginConfigFolder);
        services.AddSingleton(settings);
        services.AddSingleton<HehExamStateService>();
        services.AddHostedService(provider => provider.GetRequiredService<HehExamStateService>());
        services.AddHostedService<NotificationExamModeService>();
        services.AddHostedService<ScheduleBridgeService>();

        services.AddAction<LaunchExamHelperAction>();
        services.AddComponent<ExamScheduleComponent>();
        services.AddRule<ExamEventRuleSettings, ExamEventRuleSettingsControl>(
            "hwwcip.exam.event",
            "考试事态变化",
            "\uE7BA",
            onHandle: ExamEventRuleSettingsControl.Handle);
        services.AddSettingsPage<HwwcipSettingsPage>();
    }
}
