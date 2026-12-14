import { Linking, Text, View } from 'react-native';
import { useTranslation } from 'react-i18next';
import { AppButton } from './AppButton';
import { ChallengeAnswerControls } from './ChallengeAnswerControls';
import { DetailField } from './DetailField';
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
    const valueStyle = { color: colors.text, fontSize: 16 };

    return (
        <View style={{ gap: Spacing.large }}>
            <View style={{ gap: Spacing.small }}>
                <Text style={[ CommonStyles.title, { color: colors.text } ]}>
                    {request.submitterName ?? t('SignatureRequest_AnonymousSubmitter')}
                </Text>
                <Text style={[ CommonStyles.instruction, { color: colors.mutedText } ]}>{t('SignatureRequest_Intro')}</Text>
            </View>
            <View style={{ backgroundColor: colors.surface, borderRadius: 8, padding: Spacing.medium, gap: Spacing.medium }}>
                <DetailField label={t('SignatureRequest_Description')}>
                    <Text testID="signature-request-description" style={valueStyle}>{request.description}</Text>
                </DetailField>
                {request.filename
                ? <DetailField label={t('SignatureRequest_Filename')}>
                    <Text style={valueStyle}>{request.filename}</Text>
                </DetailField>
                : null}
                {request.mimeType
                ? <DetailField label={t('SignatureRequest_MimeType')}>
                    <Text style={valueStyle}>{request.mimeType}</Text>
                </DetailField>
                : null}
                <DetailField label={t('SignatureRequest_DataSize')}>
                    <Text style={valueStyle}>{formatDataSize(request.dataSize)}</Text>
                </DetailField>
                <DetailField label="SHA512">
                    <Text testID="signature-request-sha512" selectable style={{ color: colors.text, fontFamily: 'monospace', fontSize: 12 }}>
                        {request.sha512}
                    </Text>
                </DetailField>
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
