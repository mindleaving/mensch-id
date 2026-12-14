import { FormEvent, useContext, useState } from 'react';
import { Alert, Button, Card, Form, FormControl, FormGroup, FormLabel, FormText } from 'react-bootstrap';
import { AsyncButton } from '../../../sharedCommonComponents/components/AsyncButton';
import { Center } from '../../../sharedCommonComponents/components/Center';
import { FileUpload } from '../../../sharedCommonComponents/components/FormControls/FileUpload';
import { showErrorAlert } from '../../../sharedCommonComponents/helpers/AlertHelpers';
import { resolveText } from '../../../sharedCommonComponents/helpers/Globalizer';
import { MenschIdFormControl } from '../../components/MenschIdFormControl';
import { SignatureRequestSenderCard } from '../../components/Signing/SignatureRequestSenderCard';
import UserContext from '../../contexts/UserContext';
import { isMenschId } from '../../helpers/MenschIdHelpers';
import { formatDataSize, MaxSignatureDataSize, postMultipartForm } from '../../helpers/SignatureRequestHelpers';
import { UserType } from '../../types/enums';
import { Models } from '../../types/models';
import { ViewModels } from '../../types/viewModels';

interface RequestSignaturePageProps {}

export const RequestSignaturePage = (props: RequestSignaturePageProps) => {

    const user = useContext(UserContext);
    const [ menschId, setMenschId ] = useState<string>(() => user?.userType === UserType.Person ? (user as ViewModels.ProfileViewModel).id ?? '' : '');
    const [ submitterName, setSubmitterName ] = useState<string>('');
    const [ description, setDescription ] = useState<string>('');
    const [ file, setFile ] = useState<File>();
    const [ filename, setFilename ] = useState<string>('');
    const [ mimeType, setMimeType ] = useState<string>('');
    const [ isSubmitting, setIsSubmitting ] = useState<boolean>(false);
    const [ creationResponse, setCreationResponse ] = useState<Models.Signing.SignatureRequestCreationResponse>();
    const isMenschIdValid = isMenschId(menschId);

    const selectFile = (selectedFile: File | undefined) => {
        setFile(selectedFile);
        setFilename(selectedFile?.name ?? '');
        setMimeType(selectedFile?.type ?? '');
    };

    const submit = async (e?: FormEvent) => {
        e?.preventDefault();
        if(!file) {
            return;
        }
        const formData = new FormData();
        formData.append('menschId', menschId);
        formData.append('submitterName', submitterName);
        formData.append('description', description);
        formData.append('filename', filename);
        formData.append('mimeType', mimeType);
        formData.append('file', file);
        setIsSubmitting(true);
        try {
            const response = await postMultipartForm('api/signatureRequests', formData);
            if(!response.ok) {
                showErrorAlert(resolveText("SignatureRequest_CouldNotCreate"), await response.text());
                return;
            }
            setCreationResponse(await response.json() as Models.Signing.SignatureRequestCreationResponse);
        } catch(error: any) {
            showErrorAlert(resolveText("SignatureRequest_CouldNotCreate"), error.message);
        } finally {
            setIsSubmitting(false);
        }
    };

    const startNewRequest = () => {
        setCreationResponse(undefined);
        selectFile(undefined);
        setDescription('');
    };

    if(creationResponse) {
        return (
            <>
                <h1>{resolveText("RequestSignature")}</h1>
                <SignatureRequestSenderCard creationResponse={creationResponse} />
                <Button onClick={startNewRequest}>{resolveText("SignatureRequest_New")}</Button>
            </>
        );
    }

    return (
        <>
            <h1>{resolveText("RequestSignature")}</h1>
            <p className='lead'>{resolveText("RequestSignature_Text")}</p>
            <Card>
                <Card.Body>
                    <Form onSubmit={submit}>
                        <FormGroup className='mb-3'>
                            <FormLabel>웃ID</FormLabel>
                            <MenschIdFormControl
                                required
                                value={menschId}
                                onChange={setMenschId}
                            />
                        </FormGroup>
                        <FormGroup className='mb-3'>
                            <FormLabel>{resolveText("SignatureRequest_SubmitterName")}</FormLabel>
                            <FormControl
                                value={submitterName}
                                onChange={e => setSubmitterName(e.target.value)}
                                maxLength={200}
                            />
                            <FormText>{resolveText("SignatureRequest_SubmitterName_Description")}</FormText>
                        </FormGroup>
                        <FormGroup className='mb-3'>
                            <FormLabel>{resolveText("SignatureRequest_Description")}</FormLabel>
                            <FormControl
                                required
                                as='textarea'
                                rows={3}
                                value={description}
                                onChange={e => setDescription(e.target.value)}
                                maxLength={2000}
                            />
                            <FormText>{resolveText("SignatureRequest_Description_Description")}</FormText>
                        </FormGroup>
                        <FormGroup className='mb-3'>
                            <FormLabel>{resolveText("SignatureRequest_Data")}</FormLabel>
                            {file
                            ? <Alert variant='info' className='d-flex justify-content-between align-items-center'>
                                <span>{file.name} ({formatDataSize(file.size)})</span>
                                <Button size='sm' variant='outline-secondary' onClick={() => selectFile(undefined)}>{resolveText("Remove")}</Button>
                            </Alert>
                            : <FileUpload
                                onDrop={files => selectFile(files[0])}
                                maxFiles={1}
                                maxSize={MaxSignatureDataSize}
                                onDropRejected={() => showErrorAlert(resolveText("SignatureRequest_FileTooLarge"))}
                                disabled={isSubmitting}
                            />}
                        </FormGroup>
                        {file
                        ? <>
                            <FormGroup className='mb-3'>
                                <FormLabel>{resolveText("SignatureRequest_Filename")}</FormLabel>
                                <FormControl
                                    value={filename}
                                    onChange={e => setFilename(e.target.value)}
                                    maxLength={255}
                                />
                            </FormGroup>
                            <FormGroup className='mb-3'>
                                <FormLabel>{resolveText("SignatureRequest_MimeType")}</FormLabel>
                                <FormControl
                                    value={mimeType}
                                    onChange={e => setMimeType(e.target.value)}
                                    maxLength={127}
                                />
                            </FormGroup>
                        </>
                        : null}
                        <Center className='mt-3'>
                            <AsyncButton
                                type='submit'
                                size='lg'
                                activeText={resolveText("Submit")}
                                executingText={resolveText("Submitting...")}
                                disabled={!isMenschIdValid || !file || !description.trim()}
                                isExecuting={isSubmitting}
                            />
                        </Center>
                    </Form>
                </Card.Body>
            </Card>
        </>
    );

};
export default RequestSignaturePage;
