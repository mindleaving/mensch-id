import { FormControl } from 'react-bootstrap';
import { resolveText } from '../../sharedCommonComponents/helpers/Globalizer';
import { formatMenschIdInput } from '../helpers/MenschIdHelpers';

interface MenschIdFormControlProps {
    value: string;
    onChange: (menschId: string) => void;
    required?: boolean;
    disabled?: boolean;
    size?: 'sm' | 'lg';
    className?: string;
}

export const MenschIdFormControl = (props: MenschIdFormControlProps) => {

    const {
        value,
        onChange,
        required,
        disabled,
        size,
        className
    } = props;

    const changeValue = (input: string) => {
        const isDeleting = input.length < value.length;
        onChange(formatMenschIdInput(input, isDeleting));
    };

    return (
        <FormControl
            value={value}
            onChange={e => changeValue(e.target.value)}
            required={required}
            disabled={disabled}
            size={size}
            className={className}
            autoComplete='off'
            autoCapitalize='characters'
            spellCheck={false}
            placeholder={resolveText("MenschIDFormatPlaceholder")}
        />
    );

};
