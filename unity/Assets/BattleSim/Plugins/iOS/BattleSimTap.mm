// A tap one can feel, for Runtime/Buzz.cs. 0 light, 1 medium, 2 heavy, 3 a victory, 4 a loss. Phones without the engine for it stay still.
#import <UIKit/UIKit.h>

static UIImpactFeedbackGenerator *taps[3];
static UINotificationFeedbackGenerator *news;

extern "C" void BattleSimTap(int kind)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (kind >= 0 && kind < 3)
        {
            if (taps[kind] == nil)
            {
                UIImpactFeedbackStyle style = kind == 0 ? UIImpactFeedbackStyleLight : kind == 1 ? UIImpactFeedbackStyleMedium : UIImpactFeedbackStyleHeavy;
                taps[kind] = [[UIImpactFeedbackGenerator alloc] initWithStyle:style];
            }
            [taps[kind] impactOccurred];
            [taps[kind] prepare];
        }
        else
        {
            if (news == nil) news = [[UINotificationFeedbackGenerator alloc] init];
            [news notificationOccurred:kind == 3 ? UINotificationFeedbackTypeSuccess : UINotificationFeedbackTypeError];
        }
    });
}
