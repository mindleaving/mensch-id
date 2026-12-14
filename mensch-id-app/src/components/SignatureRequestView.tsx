import { Linking, Text, View } from 'react-native';
import { useTranslation } from 'react-i18next';
import { AppButton } from './AppButton';
import { ChallengeAnswerControls } from './ChallengeAnswerControls';
import { buildSignatureRequestWebsiteUrl, formatDataSize } from '../helpers/SignatureRequestHelpers';
import { useThemeColors } from '../hooks/useThemeColors';
import { CommonStyles, Spacing } from '../styles/Theme';
import { ViewModels } from '../types/viewModels';

interface SignatureRequestViewProps {
    request: ViewModels.SignatureRequestViewModel;
    isSubmitting: boolean;
    onSign: () => void;
    onReject: () => void;
}

export const SignatureRequestView = (props: SignatureRequestViewProps) => {

    const {
        request,
        isSubmitting,
        onSign,
        onReject
    } = props;
    const { t } = useTranslation();
    const colors = useThemeColors();
    const labelStyle = [ CommonStyles.label, { color: colors.mutedText, textAlign: 'left' as const } ];
    const valueStyle = { color: colors.text, fontSize: 16 };

    return (
        <View style={{ gap: Spacing.large }}>
            <View style={{ gap: Spacing.small }}>
                <Text style={[ CommonStyles.title, { color: colors.text } ]}>
                    {request.submitterName ?? t('SignatureRequest_AnonymousSubmitter')}
                </Text>
                <Text style={[ CommonStyles.instruction, { color: colors.mutedText } ]}>{t('SignatureRequest_Intro')}</Text>
            </View>
            <View style={{ backgroundColor: colors.surface, borderRadius: 8, padding: Spacing.medium, gap: Spacing.small }}>
                <Text style={labelStyle}>{t('SignatureRequest_Description')}</Text>
                <Text testID="signature-request-description" style={valueStyle}>{request.description}</Text>
                {request.filename
                ? <>
                    <Text style={labelStyle}>{t('SignatureRequest_Filename')}</Text>
                    <Text style={valueStyle}>{request.filename}</Text>
                </>
                : null}
                {request.mimeType
                ? <>
                    <Text style={labelStyle}>{t('SignatureRequest_MimeType')}</Text>
                    <Text style={valueStyle}>{request.mimeType}</Text>
                </>
                : null}
                <Text style={labelStyle}>{t('SignatureRequest_DataSize')}</Text>
                <Text style={valueStyle}>{formatDataSize(request.dataSize)}</Text>
                <Text style={labelStyle}>SHA512</Text>
                <Text testID="signature-request-sha512" selectable style={{ color: colors.text, fontFamily: 'monospace', fontSize: 12 }}>
                    {request.sha512}
                </Text>
            </View>
            <AppButton
                testID="signature-request-view-data"
                title={t('SignatureRequest_ViewData')}
                icon="open-in-new"
                variant="outline"
                onPress={() => Linking.openURL(buildSignatureRequestWebsiteUrl(request.id))}
            />
            <ChallengeAnswerControls
                expiresAt={request.expiresAt}
                acceptTitle={t('SignatureRequest_SlideToSign')}
                acceptTestID="signature-request-sign"
                rejectTestID="signature-request-reject"
                isSubmitting={isSubmitting}
                onAccept={onSign}
                onReject={onReject}
            />
        </View>
    );
};
