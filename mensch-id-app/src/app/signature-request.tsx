import { useEffect, useState } from 'react';
import { ActivityIndicator, ScrollView, Text } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { useAuth } from '../auth/AuthContext';
import { ApiError } from '../communication/ApiClient';
import { AppButton } from '../components/AppButton';
import { SignatureRequestView } from '../components/SignatureRequestView';
import { getAnswerPath, isValidSignatureRequestId } from '../helpers/SignatureRequestHelpers';
import { useThemeColors } from '../hooks/useThemeColors';
import { CommonStyles, Spacing } from '../styles/Theme';
import { SignatureRequestState } from '../types/enums';
import { ViewModels } from '../types/viewModels';

const SignatureRequestScreen = () => {

    const { t } = useTranslation();
    const insets = useSafeAreaInsets();
    const colors = useThemeColors();
    const router = useRouter();
    const auth = useAuth();
    const { id } = useLocalSearchParams<{ id: string }>();
    const [ request, setRequest ] = useState<ViewModels.SignatureRequestViewModel>();
    const isIdValid = isValidSignatureRequestId(id);
    const [ isLoading, setIsLoading ] = useState<boolean>(isIdValid);
    const [ isSubmitting, setIsSubmitting ] = useState<boolean>(false);
    const [ answer, setAnswer ] = useState<SignatureRequestState>();
    const [ errorMessage, setErrorMessage ] = useState<string>();

    useEffect(() => {
        if(!isIdValid) {
            return;
        }
        let isCancelled = false;
        const loadRequest = async () => {
            try {
                const loadedRequest = await auth.apiClient.get<ViewModels.SignatureRequestViewModel>(`api/signatureRequests/${id}`);
                if(!isCancelled) {
                    setRequest(loadedRequest);
                }
            } catch (error) {
                const isNotFound = error instanceof ApiError && error.statusCode === 404;
                if(!isCancelled) {
                    setErrorMessage(t(isNotFound ? 'SignatureRequest_NotFound' : 'SignatureRequest_CouldNotLoad'));
                }
            } finally {
                if(!isCancelled) {
                    setIsLoading(false);
                }
            }
        };
        loadRequest();
        return () => {
            isCancelled = true;
        };
    }, [ id, isIdValid, auth.apiClient, t ]);

    const submitAnswer = async (selectedAnswer: SignatureRequestState) => {
        setIsSubmitting(true);
        setErrorMessage(undefined);
        try {
            await auth.apiClient.postWithoutResponse(`api/signatureRequests/${id}/${getAnswerPath(selectedAnswer)}`);
            setAnswer(selectedAnswer);
        } catch (error) {
            const isConflictOrGone = error instanceof ApiError && (error.statusCode === 409 || error.statusCode === 410);
            setErrorMessage(t(isConflictOrGone ? 'ServiceChallenge_NoLongerAnswerable' : 'ServiceChallenge_CouldNotAnswer'));
        } finally {
            setIsSubmitting(false);
        }
    };

    if(isLoading) {
        return (
            <ScrollView contentContainerStyle={[ CommonStyles.scrollContent, CommonStyles.centered ]}>
                <ActivityIndicator size="large" color={colors.primary} />
            </ScrollView>
        );
    }
    if(answer) {
        return (
            <ScrollView contentContainerStyle={[ CommonStyles.scrollContent, CommonStyles.centered, { gap: Spacing.large } ]}>
                <Text testID="signature-request-result" style={[ CommonStyles.title, { color: colors.text } ]}>
                    {t(answer === SignatureRequestState.Signed ? 'SignatureRequest_Signed' : 'SignatureRequest_Rejected')}
                </Text>
                <AppButton title={t('ServiceChallenge_Done')} onPress={() => router.canDismiss() ? router.dismissTo('/') : router.replace('/')} />
            </ScrollView>
        );
    }
    return (
        <ScrollView contentContainerStyle={[ CommonStyles.scrollContent, { gap: Spacing.large, paddingBottom: insets.bottom + Spacing.large * 2 } ]}>
            {request
            ? <SignatureRequestView
                request={request}
                isSubmitting={isSubmitting}
                onSign={() => submitAnswer(SignatureRequestState.Signed)}
                onReject={() => submitAnswer(SignatureRequestState.Rejected)}
            />
            : null}
            {!isIdValid
            ? <Text style={[ CommonStyles.instruction, { color: colors.danger } ]}>{t('SignatureRequest_NotFound')}</Text>
            : null}
            {errorMessage
            ? <Text style={[ CommonStyles.instruction, { color: colors.danger } ]}>{errorMessage}</Text>
            : null}
        </ScrollView>
    );
};

export default SignatureRequestScreen;
