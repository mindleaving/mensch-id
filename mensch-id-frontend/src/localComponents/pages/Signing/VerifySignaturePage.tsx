import { FormEvent, useState } from 'react';
import { Alert, Button, Card, Form, FormControl, FormGroup, FormLabel, FormText } from 'react-bootstrap';
import { AsyncButton } from '../../../sharedCommonComponents/components/AsyncButton';
import { Center } from '../../../sharedCommonComponents/components/Center';
import { FileUpload } from '../../../sharedCommonComponents/components/FormControls/FileUpload';
import { showErrorAlert } from '../../../sharedCommonComponents/helpers/AlertHelpers';
import { resolveText } from '../../../sharedCommonComponents/helpers/Globalizer';
import { SignatureVerificationResultView } from '../../components/Signing/SignatureVerificationResultView';
import { formatDataSize, MaxSignatureDataSize, postMultipartForm } from '../../helpers/SignatureRequestHelpers';
import { Models } from '../../types/models';

interface VerifySignaturePageProps {}

export const VerifySignaturePage = (props: VerifySignaturePageProps) => {

    const [ file, setFile ] = useState<File>();
    const [ signature, setSignature ] = useState<string>('');
    const [ isVerifying, setIsVerifying ] = useState<boolean>(false);
    const [ result, setResult ] = useState<Models.Signing.SignatureVerificationResult>();

    const loadSignatureFile = async (signatureFile: File | undefined) => {
        if(!signatureFile) {
            return;
        }
        const signatureText = await signatureFile.text();
        setSignature(signatureText.trim());
    };

    const verify = async (e?: FormEvent) => {
        e?.preventDefault();
        if(!file) {
            return;
        }
        const formData = new FormData();
        formData.append('signature', signature);
        formData.append('file', file);
        setIsVerifying(true);
        setResult(undefined);
        try {
            const response = await postMultipartForm('api/signatures/verify', formData);
            if(!response.ok) {
                showErrorAlert(resolveText("VerifySignature_CouldNotVerify"), await response.text());
                return;
            }
            setResult(await response.json() as Models.Signing.SignatureVerificationResult);
        } catch(error: any) {
            showErrorAlert(resolveText("VerifySignature_CouldNotVerify"), error.message);
        } finally {
            setIsVerifying(false);
        }
    };

    return (
        <>
            <h1>{resolveText("VerifySignature")}</h1>
            <p className='lead'>{resolveText("VerifySignature_Text")}</p>
            <Card>
                <Card.Body>
                    <Form onSubmit={verify}>
                        <FormGroup className='mb-3'>
                            <FormLabel>{resolveText("VerifySignature_OriginalFile")}</FormLabel>
                            {file
                            ? <Alert variant='info' className='d-flex justify-content-between align-items-center'>
                                <span>{file.name} ({formatDataSize(file.size)})</span>
                                <Button size='sm' variant='outline-secondary' onClick={() => setFile(undefined)}>{resolveText("Remove")}</Button>
                            </Alert>
                            : <FileUpload
                                onDrop={files => setFile(files[0])}
                                maxFiles={1}
                                maxSize={MaxSignatureDataSize}
                                onDropRejected={() => showErrorAlert(resolveText("SignatureRequest_FileTooLarge"))}
                            />}
                        </FormGroup>
                        <FormGroup className='mb-3'>
                            <FormLabel>{resolveText("VerifySignature_Signature")}</FormLabel>
                            <FileUpload
                                onDrop={files => loadSignatureFile(files[0])}
                                maxFiles={1}
                                maxSize={1024 * 1024}
                            />
                            <FormControl
                                className='mt-2'
                                as='textarea'
                                rows={4}
                                value={signature}
                                onChange={e => setSignature(e.target.value)}
                                placeholder='eyJ...'
                            />
                            <FormText>{resolveText("VerifySignature_Signature_Description")}</FormText>
                        </FormGroup>
                        <Center className='mt-3'>
                            <AsyncButton
                                type='submit'
                                activeText={resolveText("VerifySignature_Verify")}
                                executingText={resolveText("VerifySignature_Verifying")}
                                disabled={!file || !signature.trim()}
                                isExecuting={isVerifying}
                            />
                        </Center>
                    </Form>
                </Card.Body>
            </Card>
            {result ? <SignatureVerificationResultView result={result} /> : null}
        </>
    );

};
export default VerifySignaturePage;
