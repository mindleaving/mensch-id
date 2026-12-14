import { useEffect, useState } from 'react';
import { Text, View } from 'react-native';
import { useTranslation } from 'react-i18next';
import { AppButton } from './AppButton';
import { SlideToConfirm } from './SlideToConfirm';
import { formatRemainingTime, getRemainingSeconds } from '../helpers/ServiceChallengeHelpers';
import { useThemeColors } from '../hooks/useThemeColors';
import { CommonStyles, Spacing } from '../styles/Theme';

interface ChallengeAnswerControlsProps {
    expiresAt: string;
    acceptTitle: string;
    acceptTestID: string;
    rejectTestID: string;
    isSubmitting: boolean;
    onAccept: () => void;
    onReject: () => void;
}

export const ChallengeAnswerControls = (props: ChallengeAnswerControlsProps) => {

    const {
        expiresAt,
        acceptTitle,
        acceptTestID,
        rejectTestID,
        isSubmitting,
        onAccept,
        onReject
    } = props;
    const { t } = useTranslation();
    const colors = useThemeColors();
    const [ remainingSeconds, setRemainingSeconds ] = useState<number>(() => getRemainingSeconds(expiresAt, Date.now()));
    const isExpired = remainingSeconds <= 0;

    useEffect(() => {
        const interval = setInterval(() => {
            setRemainingSeconds(getRemainingSeconds(expiresAt, Date.now()));
        }, 1000);
        return () => clearInterval(interval);
    }, [ expiresAt ]);

    return (
        <View style={{ gap: Spacing.large }}>
            <Text style={[ CommonStyles.instruction, { color: isExpired ? colors.danger : colors.mutedText } ]}>
                {isExpired
                ? t('ServiceChallenge_Expired')
                : t('ServiceChallenge_ExpiresIn', { time: formatRemainingTime(remainingSeconds) })}
            </Text>
            <SlideToConfirm
                testID={acceptTestID}
                title={acceptTitle}
                disabled={isExpired || isSubmitting}
                onConfirm={onAccept}
            />
            <View style={{ height: Spacing.large }} />
            <AppButton
                testID={rejectTestID}
                title={t('ServiceChallenge_Reject')}
                icon="close"
                variant="danger"
                disabled={isExpired || isSubmitting}
                onPress={onReject}
            />
        </View>
    );
};
