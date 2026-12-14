export const MenschIdDatePartLength = 8;
export const MenschIdSuffixLength = 5;
export const MenschIdSuffixCharacters = 'ACDEFGHJKLMNPQRSTUVWXYZ2345679';
export const MenschIdMaxLength = MenschIdDatePartLength + 1 + MenschIdSuffixLength;

const MenschIdPattern = new RegExp(`^[0-9]{${MenschIdDatePartLength}}-[${MenschIdSuffixCharacters}]{${MenschIdSuffixLength}}$`);

export const isMenschId = (str: string) => MenschIdPattern.test(str.trim().toUpperCase());

export const formatMenschIdInput = (input: string, isDeleting: boolean): string => {
    let datePart = '';
    let suffix = '';
    for (const character of input.toUpperCase()) {
        if(datePart.length < MenschIdDatePartLength) {
            if(character >= '0' && character <= '9') {
                datePart += character;
            }
            continue;
        }
        if(suffix.length < MenschIdSuffixLength && MenschIdSuffixCharacters.includes(character)) {
            suffix += character;
        }
    }
    if(datePart.length < MenschIdDatePartLength) {
        return datePart;
    }
    if(suffix.length === 0 && isDeleting) {
        return datePart;
    }
    return `${datePart}-${suffix}`;
};
