import { captureForm } from './capture-form';

describe('captureForm', () => {
  it('sends every image under "images" with a file name', () => {
    const form = captureForm([new Blob(['a']), new File(['b'], 'thumb.png')]);
    const images = form.getAll('images') as File[];
    expect(images.length).toBe(2);
    expect(images[0].name).toBe('capture-1.jpg');
    expect(images[1].name).toBe('thumb.png');
  });

  it('records how the capture was taken', () => {
    expect(captureForm([]).get('source')).toBe('Camera');
    expect(captureForm([], {}, 'Upload').get('source')).toBe('Upload');
  });

  it('adds only the fields that have a value', () => {
    const form = captureForm([], { login: 'alice', pendingToken: null, position: undefined, empty: '' });
    expect(form.get('login')).toBe('alice');
    expect(form.has('pendingToken')).toBe(false);
    expect(form.has('position')).toBe(false);
    expect(form.has('empty')).toBe(false);
  });
});
