import { useState } from 'react';
import { KeyboardAvoidingView, ScrollView, Text, TextInput, View } from 'react-native';
import { useTranslation } from 'react-i18next';
import { useAuth } from '../auth/AuthContext';
import { AppButton } from '../components/AppButton';
import { CreatedChallengeView } from '../components/CreatedChallengeView';
import { DefaultChallengeLength } from '../helpers/ConfigurationHelpers';
import { isMenschId, normalizeMenschId, formatMenschIdInput } from '../helpers/MenschIdHelpers';
import { useThemeColors } from '../hooks/useThemeColors';
import { CommonStyles, Spacing } from '../styles/Theme';
import { Models } from '../types/models';

const CreateChallengeScreen = () => {

    const { t } = useTranslation();
    const colors = useThemeColors();
    const auth = useAuth();
    const [ menschId, setMenschId ] = useState<string>('');
    const [ isSubmitting, setIsSubmitting ] = useState<boolean>(false);
    const [ hasError, setHasError ] = useState<boolean>(false);
    const [ challenge, setChallenge ] = useState<Models.MenschIdChallenge>();
    const isValidMenschId = isMenschId(menschId);

    const createChallenge = async () => {
        if(!isValidMenschId) {
            return;
        }
        setIsSubmitting(true);
        setHasError(false);
        try {
            const encodedMenschId = encodeURIComponent(normalizeMenschId(menschId));
            const createdChallenge = await auth.apiClient.post<Models.MenschIdChallenge>(
                `api/id/${encodedMenschId}/challenge?challengeLength=${DefaultChallengeLength}`);
            setChallenge(createdChallenge);
        } catch {
            setHasError(true);
        } finally {
            setIsSubmitting(false);
        }
    };

    const startOver = () => {
        setChallenge(undefined);
        setMenschId('');
    };

    if(challenge) {
        return (
            <ScrollView contentContainerStyle={[ CommonStyles.scrollContent, CommonStyles.centered, { gap: Spacing.large } ]}>
                <CreatedChallengeView challenge={challenge} />
                <AppButton title={t('NewChallenge')} icon="refresh" variant="outline" onPress={startOver} />
            </ScrollView>
        );
    }
    return (
        <KeyboardAvoidingView style={{ flex: 1 }} behavior="padding">
            <ScrollView
                keyboardShouldPersistTaps="handled"
                automaticallyAdjustKeyboardInsets
                contentContainerStyle={[ CommonStyles.scrollContent, { gap: Spacing.large, paddingTop: Spacing.large } ]}
            >
                <View style={{ alignItems: 'center' }}>
                    <Text nativeID="mensch-id-label" style={[ CommonStyles.label, { color: colors.text } ]}>{t('CreateChallenge_MenschId')}</Text>
                    <TextInput
                        testID="target-mensch-id"
                        accessibilityLabelledBy="mensch-id-label"
                        accessibilityLabel={t('CreateChallenge_MenschId')}
                        value={menschId}
                        onChangeText={text => setMenschId(previousValue => formatMenschIdInput(text, previousValue))}
                        placeholder={t('MenschIDFormatPlaceholder')}
                        placeholderTextColor={colors.mutedText}
                        autoCapitalize="characters"
                        autoCorrect={false}
                        maxLength={14}
                        onSubmitEditing={createChallenge}
                        style={[ CommonStyles.input, { color: colors.text, borderColor: colors.border } ]}
                    />
                    {menschId.length >= 14 && !isValidMenschId
                    ? <Text style={[ CommonStyles.instruction, { color: colors.danger, marginTop: Spacing.small } ]}>{t('CreateChallenge_InvalidMenschId')}</Text>
                    : null}
                </View>
                <View style={{ alignItems: 'center' }}>
                    <AppButton
                        title={t('CreateChallenge_Submit')}
                        icon="shield-check"
                        testID="create-challenge-submit"
                        disabled={!isValidMenschId}
                        isLoading={isSubmitting}
                        onPress={createChallenge}
                    />
                </View>
                {hasError
                ? <Text style={[ CommonStyles.instruction, { color: colors.danger } ]}>{t('Challenge_CouldNotSend')}</Text>
                : null}
                <Text style={[ CommonStyles.instruction, { color: colors.mutedText } ]}>{t('SendChallenge_Text')}</Text>
            </ScrollView>
        </KeyboardAvoidingView>
    );
};

export default CreateChallengeScreen;
