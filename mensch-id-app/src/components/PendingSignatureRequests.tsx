import { useCallback, useState } from 'react';
import { Pressable, Text, View } from 'react-native';
import { MaterialCommunityIcons } from '@expo/vector-icons';
import { useFocusEffect, useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { useAuth } from '../auth/AuthContext';
import { buildSignatureRequestRoute, formatExpiryTime } from '../helpers/SignatureRequestHelpers';
import { useIsAppActive } from '../hooks/useIsAppActive';
import { useThemeColors } from '../hooks/useThemeColors';
import { Spacing } from '../styles/Theme';
import { ViewModels } from '../types/viewModels';

interface PendingSignatureRequestsProps {}

export const PendingSignatureRequests = (props: PendingSignatureRequestsProps) => {

    const { t } = useTranslation();
    const colors = useThemeColors();
    const router = useRouter();
    const auth = useAuth();
    const isAppActive = useIsAppActive();
    const [ requests, setRequests ] = useState<ViewModels.SignatureRequestViewModel[]>([]);

    const loadRequests = useCallback(async () => {
        try {
            const loadedRequests = await auth.apiClient.get<ViewModels.SignatureRequestViewModel[]>('api/signatureRequests');
            setRequests(loadedRequests);
        } catch {
            setRequests([]);
        }
    }, [ auth.apiClient ]);

    useFocusEffect(useCallback(() => {
        if(isAppActive) {
            loadRequests();
        }
    }, [ isAppActive, loadRequests ]));

    if(requests.length === 0) {
        return null;
    }

    return (
        <View testID="pending-signature-requests" style={{ gap: Spacing.small }}>
            <Text style={{ color: colors.text, fontSize: 18, fontWeight: '600' }}>{t('SignatureRequest_PendingTitle')}</Text>
            {requests.map(request => (
                <Pressable
                    key={request.id}
                    testID={`signature-request-${request.id}`}
                    accessibilityRole="button"
                    onPress={() => router.push(buildSignatureRequestRoute(request.id))}
                    style={{
                        flexDirection: 'row',
                        alignItems: 'center',
                        gap: Spacing.small,
                        padding: Spacing.medium,
                        borderWidth: 1,
                        borderColor: colors.border,
                        borderRadius: 8,
                        backgroundColor: colors.surface
                    }}
                >
                    <MaterialCommunityIcons name="file-sign" size={28} color={colors.primary} />
                    <View style={{ flex: 1, gap: 2 }}>
                        <Text style={{ color: colors.text, fontSize: 16, fontWeight: '600' }}>
                            {request.submitterName ?? t('SignatureRequest_AnonymousSubmitter')}
                        </Text>
                        <Text numberOfLines={2} style={{ color: colors.text }}>{request.description}</Text>
                        <Text style={{ color: colors.mutedText, fontSize: 13 }}>
                            {t('SignatureRequest_ExpiresAt', { time: formatExpiryTime(request.expiresAt) })}
                        </Text>
                    </View>
                    <MaterialCommunityIcons name="chevron-right" size={24} color={colors.mutedText} />
                </Pressable>
            ))}
        </View>
    );
};
