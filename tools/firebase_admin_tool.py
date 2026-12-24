#!/usr/bin/env python3
"""Trusted computer only. Never place a service account secret inside the app."""
import argparse
import getpass
import re
import time
from pathlib import Path
import firebase_admin
from firebase_admin import auth, credentials, firestore

def phone_number(value):
    p = re.sub(r'[\s-]+', '', value)
    if p.startswith('+91'):
        p = p[3:]
    if not re.fullmatch(r'[6-9][0-9]{9}', p):
        raise SystemExit('Use a valid 10-digit Indian mobile number.')
    return p

def password_prompt():
    p = getpass.getpass('New temporary password (8+ characters): ')
    if len(p) < 8 or p != getpass.getpass('Repeat password: '):
        raise SystemExit('Passwords must match and be at least 8 characters.')
    return p

def main():
    parser = argparse.ArgumentParser(description='MangalRam trusted administrator tool')
    parser.add_argument('--credential', required=True, type=Path, help='Local service-account JSON path (outside repository)')
    parser.add_argument('--project', required=True, help='Expected Firebase project ID')
    sub = parser.add_subparsers(dest='command', required=True)
    for action in ['create','replace-unlinked']:
        p = sub.add_parser(action)
        p.add_argument('phone'); p.add_argument('name')
        p.add_argument('--role', choices=['Admin','Treasurer','Resident'], default='Admin' if action=='create' else 'Resident')
        p.add_argument('--flat', default='')
    p = sub.add_parser('reset-password'); p.add_argument('phone')
    args = parser.parse_args()
    cred = credentials.Certificate(str(args.credential))
    if cred.project_id != args.project:
        raise SystemExit('Credential project ID does not match --project.')
    firebase_admin.initialize_app(cred)
    db = firestore.client()
    phone=phone_number(args.phone)
    email=phone+'@mangalram.example'
    if args.command=='reset-password':
        user = auth.get_user_by_email(email)
        ref=db.collection('users').document(user.uid)
        if not ref.get().exists:
            raise SystemExit('Account has no app profile. Use replace-unlinked after verification.')
        p=password_prompt()
        # Invalidate all previously authenticated app sessions at the Firestore rule layer.
        ref.update({'validAfter': int(time.time())+1})
        auth.update_user(user.uid,password=p)
        auth.revoke_refresh_tokens(user.uid)
        print('Password reset. Share it privately. The user must sign in again.')
        return
    flat=args.flat.strip().upper()
    if args.role=='Resident' and not flat:
        raise SystemExit('Resident requires --flat.')
    if flat and (not re.fullmatch(r'[A-Z0-9-]{1,20}',flat) or not db.collection('flats').document(flat).get().exists):
        raise SystemExit('Flat not found. Create it in the app first.')
    name=args.name.strip()
    if not name or len(name)>100:
        raise SystemExit('Name must be 1–100 characters.')
    if args.command=='replace-unlinked':
        existing=auth.get_user_by_email(email)
        if db.collection('users').document(existing.uid).get().exists:
            raise SystemExit('Existing account already has a profile; use reset-password, not replacement.')
        if input(f'Type {phone} to replace only this unlinked Auth account: ').strip()!=phone:
            raise SystemExit('Cancelled.')
        p=password_prompt()
        auth.delete_user(existing.uid)
    else:
        p=password_prompt()
    user=auth.create_user(email=email,password=p,display_name=name)
    ref=db.collection('users').document(user.uid)
    try:
        ref.create({'phone':phone,'name':name,'role':args.role,'flatId':flat,'active':True,
                    'validAfter':0,'createdBy':'trusted-bootstrap','createdAt':firestore.SERVER_TIMESTAMP})
    except Exception:
        print('Auth account created but profile creation not confirmed. Inspect Firestore before retrying. UID:',user.uid)
        raise
    print('Authorized account created. UID:',user.uid)

if __name__=='__main__':
    main()
