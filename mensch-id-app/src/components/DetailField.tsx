import { PropsWithChildren } from 'react';
import { Text, View } from 'react-native';
import { useThemeColors } from '../hooks/useThemeColors';

interface DetailFieldProps {
    label: string;
}

export const DetailField = (props: PropsWithChildren<DetailFieldProps>) => {

    const { label, children } = props;
    const colors = useThemeColors();

    return (
        <View style={{ gap: 2 }}>
            <Text style={{ color: colors.mutedText, fontSize: 13, fontWeight: '600' }}>{label}</Text>
            {children}
        </View>
    );
};
